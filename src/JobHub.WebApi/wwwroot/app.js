(() => {
  "use strict";

  const apiRoot = "/api/v1";
  const state = {
    accessToken: null,
    email: null,
    role: null,
    jobs: [],
    employerJobs: [],
    currentPage: 1,
    totalPages: 0,
    selectedJob: null,
    pendingJobId: null,
    interviewToken: null,
    interviewResponseAllowed: false,
    toastTimer: null
  };

  const byId = (id) => document.getElementById(id);
  const roles = {
    Student: "Sinh viên",
    Employer: "Nhà tuyển dụng",
    Admin: "Quản trị viên"
  };
  const statuses = {
    Applied: "Đã nộp",
    Screening: "Đang sàng lọc",
    InterviewInvited: "Đã mời phỏng vấn",
    InterviewConfirmed: "Đã xác nhận phỏng vấn",
    Hired: "Đã nhận việc",
    Rejected: "Đã từ chối",
    Draft: "Bản nháp",
    Pending: "Chờ duyệt",
    Approved: "Đang tuyển",
    Closed: "Đã đóng",
    Active: "Còn hiệu lực",
    Used: "Đã sử dụng",
    Expired: "Đã hết hạn",
    RescheduleRequested: "Đã đề xuất đổi lịch"
  };
  const workflow = ["Applied", "Screening", "InterviewInvited", "InterviewConfirmed", "Hired"];

  class ApiFailure extends Error {
    constructor(status, problem) {
      super(problem?.detail || problem?.title || `Yêu cầu thất bại (${status}).`);
      this.status = status;
      this.problem = problem || {};
    }
  }

  function node(tag, className, text) {
    const item = document.createElement(tag);
    if (className) item.className = className;
    if (text !== undefined && text !== null) item.textContent = String(text);
    return item;
  }

  function clear(element) {
    element.replaceChildren();
  }

  function formatMoney(value) {
    return new Intl.NumberFormat("vi-VN", {
      maximumFractionDigits: 0
    }).format(Number(value) || 0);
  }

  function formatDate(value, withTime = false) {
    if (!value) return "—";
    const date = new Date(value);
    if (Number.isNaN(date.getTime())) return "—";
    return new Intl.DateTimeFormat("vi-VN", {
      timeZone: "Asia/Ho_Chi_Minh",
      dateStyle: "medium",
      ...(withTime ? { timeStyle: "short" } : {})
    }).format(date);
  }

  function localDateTimeValue(value) {
    if (!value) return "";
    const date = new Date(value);
    if (Number.isNaN(date.getTime())) return "";
    const localDate = new Date(date.getTime() - date.getTimezoneOffset() * 60000);
    return localDate.toISOString().slice(0, 16);
  }

  function toUtcIso(value) {
    const date = new Date(value);
    if (Number.isNaN(date.getTime())) throw new Error("Vui lòng nhập ngày giờ hợp lệ.");
    return date.toISOString();
  }

  function statusLabel(status) {
    return statuses[status] || String(status || "Chưa xác định");
  }

  function setBusy(button, busy, busyText = "Đang xử lý…") {
    if (!button) return;
    if (busy) {
      button.dataset.originalText = button.textContent;
      button.textContent = busyText;
      button.disabled = true;
    } else {
      button.textContent = button.dataset.originalText || button.textContent;
      button.disabled = false;
      delete button.dataset.originalText;
    }
  }

  function showToast(message, isError = false) {
    const toast = byId("toast");
    toast.textContent = message;
    toast.classList.toggle("is-error", isError);
    toast.hidden = false;
    window.clearTimeout(state.toastTimer);
    state.toastTimer = window.setTimeout(() => {
      toast.hidden = true;
    }, 4200);
  }

  function showProblem(error) {
    const problem = error instanceof ApiFailure ? error.problem : {};
    byId("problemTitle").textContent = problem.title || "Không thể hoàn tất yêu cầu";
    byId("problemDetail").textContent = problem.detail || error.message || "Vui lòng thử lại.";
    const errors = byId("problemErrors");
    clear(errors);
    if (problem.errors && typeof problem.errors === "object") {
      for (const [field, messages] of Object.entries(problem.errors)) {
        const values = Array.isArray(messages) ? messages : [messages];
        for (const message of values) {
          errors.append(node("li", "", `${field}: ${message}`));
        }
      }
    }
    byId("problemTrace").textContent = problem.traceId ? `Mã truy vết: ${problem.traceId}` : "";
    byId("problemAlert").hidden = false;
    if (error instanceof ApiFailure && error.status === 401) {
      showToast("Phiên đăng nhập không hợp lệ hoặc đã hết hạn. Vui lòng đăng nhập lại.", true);
    }
  }

  async function readResponse(response) {
    if (response.status === 204) return null;
    const text = await response.text();
    if (!text) return null;
    try {
      return JSON.parse(text);
    } catch {
      return { detail: text };
    }
  }

  async function refreshSession(silent = true) {
    try {
      const response = await fetch(`${apiRoot}/auth/refresh`, {
        method: "POST",
        credentials: "same-origin",
        headers: { Accept: "application/json, application/problem+json" }
      });
      const data = await readResponse(response);
      if (!response.ok || !data?.accessToken) {
        state.accessToken = null;
        state.email = null;
        state.role = null;
        updateSessionUi();
        return false;
      }
      acceptSession(data);
      return true;
    } catch (error) {
      state.accessToken = null;
      state.email = null;
      state.role = null;
      updateSessionUi();
      if (!silent) showProblem(error);
      return false;
    }
  }

  async function api(path, options = {}, retryAfterRefresh = true) {
    const headers = new Headers(options.headers || {});
    headers.set("Accept", "application/json, application/problem+json");
    if (options.body && !headers.has("Content-Type")) {
      headers.set("Content-Type", "application/json");
    }
    if (state.accessToken) headers.set("Authorization", `Bearer ${state.accessToken}`);

    const response = await fetch(`${apiRoot}${path}`, {
      ...options,
      headers,
      credentials: "same-origin",
      cache: "no-store"
    });
    const data = await readResponse(response);
    if (response.status === 401
      && retryAfterRefresh
      && state.accessToken
      && !path.startsWith("/auth/")) {
      const refreshed = await refreshSession();
      if (refreshed) return api(path, options, false);
    }
    if (!response.ok) throw new ApiFailure(response.status, data);
    return data;
  }

  function acceptSession(data) {
    state.accessToken = data.accessToken;
    state.email = data.email;
    state.role = (data.roles || []).find((role) => Object.hasOwn(roles, role)) || null;
    updateSessionUi();
  }

  function updateSessionUi() {
    const signedIn = Boolean(state.accessToken && state.role);
    byId("sessionLabel").textContent = signedIn
      ? `${roles[state.role]} · ${state.email}`
      : "Khách";
    byId("authButton").hidden = signedIn;
    byId("logoutButton").hidden = !signedIn;
    document.querySelectorAll(".role-nav").forEach((item) => {
      item.hidden = !signedIn || item.dataset.nav !== state.role.toLowerCase();
    });
    if (signedIn && state.pendingJobId) {
      const job = state.jobs.find((item) => item.id === state.pendingJobId);
      if (job && state.role === "Student") openApplication(job);
      state.pendingJobId = null;
    }
  }

  function showScreen(name) {
    const screenName = name === "auth" ? "auth" : name;
    document.querySelectorAll(".screen").forEach((screen) => {
      screen.classList.toggle("is-active", screen.dataset.screen === screenName);
    });
    document.querySelectorAll(".nav-link").forEach((link) => {
      link.classList.toggle("is-active", link.dataset.nav === screenName);
    });

    if (screenName === "student" && state.role === "Student") loadStudentApplications();
    if (screenName === "employer" && state.role === "Employer") loadEmployerJobs();
    if (screenName === "admin" && state.role === "Admin") loadModerationQueue();
    window.scrollTo({ top: 0, behavior: "smooth" });
  }

  function requireRole(role) {
    if (state.role !== role || !state.accessToken) {
      showScreen("auth");
      showToast(`Đăng nhập bằng vai trò ${roles[role]} để tiếp tục.`);
      return false;
    }
    return true;
  }

  function makeTag(text, extraClass = "") {
    return node("span", `tag ${extraClass}`.trim(), text);
  }

  function makeButton(text, className, action, values = {}) {
    const button = node("button", `button ${className}`.trim(), text);
    button.type = "button";
    button.dataset.action = action;
    for (const [key, value] of Object.entries(values)) {
      button.dataset[key] = value;
    }
    return button;
  }

  function safeExternalLink(url, label) {
    try {
      const parsed = new URL(url);
      if (parsed.protocol !== "https:") return node("span", "", "Liên kết CV không an toàn");
      const link = node("a", "", label || url);
      link.href = parsed.href;
      link.target = "_blank";
      link.rel = "noopener noreferrer";
      return link;
    } catch {
      return node("span", "", "Liên kết CV không hợp lệ");
    }
  }

  async function loadPublicJobs() {
    const form = byId("jobSearch");
    const values = new FormData(form);
    const params = new URLSearchParams({
      page: String(state.currentPage),
      pageSize: "20"
    });
    for (const key of ["search", "district", "shift", "minSalary", "maxSalary"]) {
      const value = String(values.get(key) || "").trim();
      if (value) params.set(key, value);
    }

    byId("jobList").setAttribute("aria-busy", "true");
    try {
      const result = await api(`/jobs?${params.toString()}`);
      state.jobs = result.items || [];
      state.currentPage = result.page || 1;
      state.totalPages = result.totalPages || 0;
      byId("jobCount").textContent = `${result.totalCount || 0} công việc`;
      byId("pageLabel").textContent = state.totalPages
        ? `Trang ${state.currentPage} / ${state.totalPages}`
        : "Không có trang";
      byId("previousPage").disabled = state.currentPage <= 1;
      byId("nextPage").disabled = !state.totalPages || state.currentPage >= state.totalPages;
      renderPublicJobs(state.jobs);
    } catch (error) {
      showProblem(error);
    } finally {
      byId("jobList").removeAttribute("aria-busy");
    }
  }

  function renderPublicJobs(jobs) {
    const list = byId("jobList");
    clear(list);
    byId("jobEmpty").hidden = jobs.length > 0;
    for (const job of jobs) {
      const card = node("article", "job-card");
      const top = node("div", "job-card-top");
      const mark = node("span", "company-mark", (job.title || "J").trim().slice(0, 1).toUpperCase());
      const tag = makeTag("Đang tuyển", "tag-status");
      top.append(mark, tag);
      card.append(top);
      card.append(node("h3", "", job.title));
      const location = node("div", "job-location", `⌖  ${job.workLocation}`);
      card.append(location);
      card.append(node("p", "job-description", job.description));
      const meta = node("div", "job-meta");
      meta.append(makeTag(job.shiftType || "Linh hoạt"));
      meta.append(makeTag(`${Math.max(0, job.headcount - job.hiredCount)} vị trí`));
      card.append(meta);
      const bottom = node("div", "job-card-bottom");
      const salary = node("div", "salary", `${formatMoney(job.salaryMin)} – ${formatMoney(job.salaryMax)} ₫`);
      salary.append(node("small", "", `Hạn nộp ${formatDate(job.expireDate)}`));
      bottom.append(salary);
      bottom.append(makeButton("Chi tiết →", "button-quiet", "job-details", { jobId: job.id }));
      card.append(bottom);
      list.append(card);
    }
  }

  function openJobDetails(job) {
    state.selectedJob = job;
    const content = byId("jobDialogContent");
    clear(content);
    content.append(node("div", "modal-kicker", "JOBHUB · TIN ĐÃ KIỂM DUYỆT"));
    content.append(node("h2", "", job.title));
    content.append(node("div", "job-location", `⌖  ${job.workLocation}`));
    const meta = node("div", "modal-job-meta");
    meta.append(makeTag(job.shiftType));
    meta.append(makeTag(`${Math.max(0, job.headcount - job.hiredCount)} vị trí còn trống`));
    meta.append(makeTag(`Nhận hồ sơ đến ${formatDate(job.expireDate)}`));
    content.append(meta);
    content.append(node("div", "modal-job-description", job.description));
    const footer = node("div", "modal-job-footer");
    footer.append(node("strong", "salary", `${formatMoney(job.salaryMin)} – ${formatMoney(job.salaryMax)} ₫`));
    footer.append(makeButton("Ứng tuyển ngay →", "button-primary", "apply-selected"));
    content.append(footer);
    byId("jobDialog").showModal();
  }

  function openApplication(job) {
    if (!requireRole("Student")) {
      state.pendingJobId = job.id;
      return;
    }
    state.selectedJob = job;
    byId("applyJobTitle").textContent = job.title;
    byId("applicationForm").reset();
    byId("applicationDialog").showModal();
  }

  function renderStatusTrack(status) {
    const track = node("div", "status-track");
    const currentIndex = workflow.indexOf(status);
    workflow.forEach((step, index) => {
      if (index > 0) track.append(node("span", "status-arrow", "→"));
      track.append(node("span", `status-step${index <= currentIndex ? " is-current" : ""}`, statusLabel(step)));
    });
    if (status === "Rejected") track.append(makeTag("Đã từ chối", "tag-status rejected"));
    return track;
  }

  async function loadStudentApplications() {
    if (!requireRole("Student")) return;
    const list = byId("studentApplications");
    try {
      const result = await api("/student/applications?page=1&pageSize=100");
      clear(list);
      byId("studentEmpty").hidden = (result.items || []).length > 0;
      for (const application of result.items || []) {
        const card = node("article", "stack-card");
        const heading = node("div", "stack-card-head");
        const titleWrap = node("div");
        titleWrap.append(node("h2", "", application.jobTitle));
        titleWrap.append(node("p", "", `${application.workLocation} · ${application.shiftType}`));
        titleWrap.append(node("p", "", `Nộp ngày ${formatDate(application.createdAt)}`));
        heading.append(titleWrap, makeTag(statusLabel(application.currentStatus), "tag-status"));
        card.append(heading);
        card.append(renderStatusTrack(application.currentStatus));
        if (application.rejectReason) {
          card.append(node("p", "", `Lý do: ${application.rejectReason}`));
        }
        card.append(safeExternalLink(application.cvUrl, "Xem CV đã nộp ↗"));
        if (application.latestInterview) {
          card.append(renderInterviewSummary(application.latestInterview));
        }
        list.append(card);
      }
    } catch (error) {
      showProblem(error);
    }
  }

  function renderInterviewSummary(interview) {
    const summary = node("div", "interview-summary");
    const fields = [
      ["Lịch phỏng vấn", formatDate(interview.startTime, true)],
      ["Thời lượng", `${interview.durationMins} phút`],
      ["Hình thức", interview.mode === "Online" ? "Trực tuyến" : "Trực tiếp"],
      ["Trạng thái liên kết", statusLabel(interview.tokenStatus)],
      ["Địa điểm / liên kết", interview.locationOrLink],
      ["Liên kết hết hạn", formatDate(interview.expiresAt, true)]
    ];
    for (const [label, value] of fields) {
      const field = node("div");
      field.append(node("span", "", label), node("strong", "", value));
      summary.append(field);
    }
    const note = node("p", "", "Mở liên kết trong email mời phỏng vấn để xác nhận, từ chối hoặc đề xuất đổi lịch.");
    note.className = "form-subtitle";
    summary.append(note);
    return summary;
  }

  async function loadEmployerJobs() {
    if (!requireRole("Employer")) return;
    try {
      const result = await api("/employer/jobs?page=1&pageSize=100");
      state.employerJobs = result.items || [];
      renderEmployerJobs(state.employerJobs);
    } catch (error) {
      showProblem(error);
    }
  }

  function renderEmployerJobs(jobs) {
    const list = byId("employerJobs");
    clear(list);
    byId("employerJobsEmpty").hidden = jobs.length > 0;
    for (const job of jobs) {
      const card = node("article", "compact-job");
      const heading = node("div", "compact-job-heading");
      const info = node("div");
      info.append(node("h3", "", job.title));
      info.append(node("p", "", `${job.workLocation} · ${job.shiftType} · Hạn ${formatDate(job.expireDate)}`));
      heading.append(info, makeTag(statusLabel(job.status), `tag-status ${job.status === "Rejected" ? "rejected" : job.status === "Pending" ? "pending" : ""}`));
      card.append(heading);
      const actions = node("div", "compact-actions");
      actions.append(makeButton("Ứng viên", "button-outline", "manage-applications", { jobId: job.id, jobTitle: job.title }));
      actions.append(makeButton("Chỉnh sửa", "button-quiet", "edit-job", { jobId: job.id }));
      card.append(actions);
      list.append(card);
    }
  }

  function resetEmployerForm() {
    const form = byId("employerJobForm");
    form.reset();
    form.elements.jobId.value = "";
    form.elements.headcount.value = "1";
    form.elements.submitForReview.checked = true;
    byId("jobFormTitle").textContent = "Tạo tin mới";
    byId("cancelJobEdit").hidden = true;
  }

  function beginEditJob(jobId) {
    const job = state.employerJobs?.find((item) => item.id === jobId);
    if (!job) {
      showProblem(new Error("Không tìm thấy tin đăng cần chỉnh sửa. Tải lại danh sách tin."));
      return;
    }
    const form = byId("employerJobForm");
    form.elements.jobId.value = job.id;
    form.elements.title.value = job.title;
    form.elements.description.value = job.description;
    form.elements.shiftType.value = job.shiftType;
    form.elements.workLocation.value = job.workLocation;
    form.elements.salaryMin.value = job.salaryMin;
    form.elements.salaryMax.value = job.salaryMax;
    form.elements.headcount.value = job.headcount;
    form.elements.expireDate.value = localDateTimeValue(job.expireDate);
    form.elements.submitForReview.checked = job.status === "Draft" || job.status === "Rejected";
    byId("jobFormTitle").textContent = "Chỉnh sửa tin";
    byId("cancelJobEdit").hidden = false;
    form.scrollIntoView({ behavior: "smooth", block: "start" });
  }

  async function loadJobApplications(jobId, jobTitle) {
    state.activeJobId = jobId;
    byId("applicationsPanel").hidden = false;
    byId("applicationsTitle").textContent = `Ứng viên · ${jobTitle}`;
    byId("jobApplications").setAttribute("aria-busy", "true");
    try {
      const result = await api(`/employer/jobs/${encodeURIComponent(jobId)}/applications?page=1&pageSize=100`);
      renderJobApplications(result.items || []);
    } catch (error) {
      showProblem(error);
    } finally {
      byId("jobApplications").removeAttribute("aria-busy");
    }
  }

  function makeScheduleForm(applicationId) {
    const form = node("form", "form-stack");
    form.dataset.scheduleApplication = applicationId;
    const start = node("label", "field");
    start.append(node("span", "", "Ngày giờ bắt đầu (cách hiện tại tối thiểu 6 giờ)"));
    const startInput = node("input");
    startInput.name = "startTime";
    startInput.type = "datetime-local";
    startInput.required = true;
    startInput.min = localDateTimeValue(new Date(Date.now() + 6 * 60 * 60 * 1000).toISOString());
    start.append(startInput);
    form.append(start);

    const timeRow = node("div", "field-row");
    const durationField = node("label", "field");
    durationField.append(node("span", "", "Thời lượng"));
    const duration = node("select");
    duration.name = "durationMins";
    for (const minutes of [15, 30, 45, 60]) {
      const option = node("option", "", `${minutes} phút`);
      option.value = String(minutes);
      duration.append(option);
    }
    durationField.append(duration);
    const modeField = node("label", "field");
    modeField.append(node("span", "", "Hình thức"));
    const mode = node("select");
    mode.name = "mode";
    for (const [value, label] of [["Online", "Trực tuyến"], ["Offline", "Trực tiếp"]]) {
      const option = node("option", "", label);
      option.value = value;
      mode.append(option);
    }
    modeField.append(mode);
    timeRow.append(durationField, modeField);
    form.append(timeRow);

    for (const [name, label, type] of [
      ["locationOrLink", "Địa điểm hoặc liên kết cuộc họp", "text"],
      ["interviewerContact", "Thông tin người phỏng vấn (không bắt buộc)", "text"]
    ]) {
      const field = node("label", "field");
      field.append(node("span", "", label));
      const input = node("input");
      input.name = name;
      input.type = type;
      input.maxLength = name === "locationOrLink" ? 500 : 200;
      input.required = name === "locationOrLink";
      field.append(input);
      form.append(field);
    }
    const submit = node("button", "button button-primary button-full", "Gửi lời mời phỏng vấn");
    submit.type = "submit";
    form.append(submit);
    return form;
  }

  function renderJobApplications(applications) {
    const list = byId("jobApplications");
    clear(list);
    byId("jobApplicationsEmpty").hidden = applications.length > 0;
    for (const application of applications) {
      const card = node("article", "applicant-card");
      card.append(node("h3", "", `Hồ sơ ${application.applicationId}`));
      card.append(makeTag(statusLabel(application.currentStatus), "tag-status"));
      card.append(node("p", "", `Nộp ${formatDate(application.createdAt)} · Ca có thể làm: ${(application.availableShifts || []).join(", ")}`));
      if (application.introductionMessage) card.append(node("p", "", application.introductionMessage));
      card.append(safeExternalLink(application.cvUrl, "Mở CV của ứng viên ↗"));
      const controls = node("div", "applicant-controls");

      if (application.currentStatus === "Applied") {
        controls.append(makeButton("Đưa vào sàng lọc", "button-primary", "transition-app", {
          applicationId: application.applicationId,
          targetStatus: "Screening"
        }));
      }
      if (application.currentStatus === "Screening") {
        controls.append(makeScheduleForm(application.applicationId));
      }
      if (["Screening", "InterviewInvited", "InterviewConfirmed"].includes(application.currentStatus)) {
        const rejectForm = node("form", "form-stack");
        rejectForm.dataset.transitionApplication = application.applicationId;
        rejectForm.dataset.targetStatus = "Rejected";
        const note = node("label", "field");
        note.append(node("span", "", "Lý do từ chối"));
        const textarea = node("textarea");
        textarea.name = "note";
        textarea.required = true;
        textarea.maxLength = 2000;
        textarea.rows = 2;
        note.append(textarea);
        rejectForm.append(note);
        const rejectButton = node("button", "button button-danger", "Từ chối hồ sơ");
        rejectButton.type = "submit";
        rejectForm.append(rejectButton);
        controls.append(rejectForm);
      }
      if (application.currentStatus === "InterviewConfirmed") {
        controls.append(makeButton("Đánh dấu đã nhận việc", "button-primary", "transition-app", {
          applicationId: application.applicationId,
          targetStatus: "Hired"
        }));
      }
      card.append(controls);
      list.append(card);
    }
  }

  async function transitionApplication(applicationId, targetStatus, note = null) {
    await api(`/employer/applications/${encodeURIComponent(applicationId)}/status`, {
      method: "PATCH",
      body: JSON.stringify({ targetStatus, note })
    });
    showToast(`Đã chuyển hồ sơ sang trạng thái ${statusLabel(targetStatus)}.`);
    const title = byId("applicationsTitle").textContent.replace(/^Ứng viên · /, "");
    const selectedJob = state.employerJobs.find((job) => job.id === state.activeJobId)
      || state.employerJobs.find((job) => job.title === title);
    if (selectedJob) await loadJobApplications(selectedJob.id, selectedJob.title);
  }

  async function loadModerationQueue() {
    if (!requireRole("Admin")) return;
    try {
      const result = await api("/admin/jobs/queue?page=1&pageSize=100");
      const list = byId("moderationQueue");
      clear(list);
      byId("moderationEmpty").hidden = (result.items || []).length > 0;
      for (const job of result.items || []) {
        const card = node("article", "moderation-card");
        card.append(makeTag("Chờ duyệt", "tag-status pending"));
        card.append(node("h2", "", job.title));
        card.append(node("p", "", job.description));
        const meta = node("div", "moderation-meta");
        meta.append(makeTag(job.workLocation));
        meta.append(makeTag(job.shiftType));
        meta.append(makeTag(`${formatMoney(job.salaryMin)} – ${formatMoney(job.salaryMax)} ₫`));
        meta.append(makeTag(`${job.headcount} vị trí`));
        card.append(meta);
        const actions = node("div", "card-actions");
        actions.append(makeButton("Duyệt tin", "button-primary", "approve-job", { jobId: job.id }));
        actions.append(makeButton("Từ chối", "button-outline", "reject-job", { jobId: job.id }));
        card.append(actions);
        list.append(card);
      }
    } catch (error) {
      showProblem(error);
    }
  }

  async function loadInterviewFromLink() {
    const params = new URLSearchParams(window.location.search);
    const token = params.get("token");
    state.interviewToken = token;
    if (token) {
      window.history.replaceState(null, "", window.location.pathname);
      showScreen("interview");
      byId("interviewHeading").textContent = "Đang xác minh lịch phỏng vấn";
      try {
        const interview = await api(`/public/interviews/verify/${encodeURIComponent(token)}`, {}, false);
        renderInterviewDetails(interview);
      } catch (error) {
        byId("interviewHeading").textContent = "Không thể xác minh liên kết";
        byId("interviewIntro").textContent = "Liên kết có thể đã hết hạn, đã sử dụng hoặc không hợp lệ.";
        byId("interviewResponseForm").hidden = true;
        showProblem(error);
      }
    }
  }

  function renderInterviewDetails(interview) {
    byId("interviewHeading").textContent = interview.canRespond
      ? "Bạn được mời phỏng vấn"
      : "Lời mời phỏng vấn không còn hiệu lực";
    byId("interviewIntro").textContent = interview.canRespond
      ? "Kiểm tra kỹ thông tin bên dưới. Liên kết chỉ được sử dụng một lần và sẽ hết hạn theo thời gian hiển thị."
      : `Trạng thái liên kết: ${statusLabel(interview.tokenStatus)}.`;
    const details = byId("interviewDetails");
    clear(details);
    for (const [label, value] of [
      ["Bắt đầu", formatDate(interview.startTime, true)],
      ["Thời lượng", `${interview.durationMins} phút`],
      ["Hình thức", interview.mode === "Online" ? "Trực tuyến" : "Trực tiếp"],
      ["Địa điểm / liên kết", interview.locationOrLink],
      ["Hạn phản hồi", formatDate(interview.expiresAt, true)],
      ["Trạng thái hồ sơ", statusLabel(interview.applicationStatus)]
    ]) {
      const field = node("div");
      field.append(node("dt", "", label), node("dd", "", value));
      details.append(field);
    }
    details.hidden = false;
    state.interviewResponseAllowed = Boolean(interview.canRespond);
    byId("interviewResponseForm").hidden = !state.interviewResponseAllowed;
  }

  function toggleInterviewResponseFields() {
    const decision = byId("interviewResponseForm").elements.decision.value;
    byId("interviewReasonField").hidden = decision === "CONFIRM";
    byId("interviewResponseForm").elements.reason.required = decision === "DECLINE";
    byId("proposedSlotFields").hidden = decision !== "RESCHEDULE";
    byId("interviewResponseForm").elements.slotOne.required = decision === "RESCHEDULE";
  }

  async function handleInterviewResponse(event) {
    event.preventDefault();
    if (!state.interviewToken || !state.interviewResponseAllowed) return;
    const form = event.currentTarget;
    const values = new FormData(form);
    const decision = String(values.get("decision"));
    const proposedSlots = [];
    if (decision === "RESCHEDULE") {
      for (const key of ["slotOne", "slotTwo"]) {
        const value = String(values.get(key) || "");
        if (value) proposedSlots.push(toUtcIso(value));
      }
    }
    const payload = {
      decision,
      reason: String(values.get("reason") || "").trim() || null,
      proposedSlots: decision === "RESCHEDULE" ? proposedSlots : null
    };
    const button = form.querySelector('button[type="submit"]');
    setBusy(button, true);
    try {
      await api(`/public/interviews/respond/${encodeURIComponent(state.interviewToken)}`, {
        method: "POST",
        body: JSON.stringify(payload)
      }, false);
      state.interviewResponseAllowed = false;
      form.hidden = true;
      byId("interviewHeading").textContent = "Phản hồi đã được ghi nhận";
      byId("interviewIntro").textContent = decision === "CONFIRM"
        ? "Bạn đã xác nhận lịch phỏng vấn. Nhà tuyển dụng sẽ nhận được thông báo."
        : decision === "DECLINE"
          ? "Bạn đã từ chối lời mời. Cảm ơn bạn đã phản hồi."
          : "Đề xuất đổi lịch đã được gửi đến nhà tuyển dụng.";
      showToast("Phản hồi của bạn đã được gửi.");
    } catch (error) {
      showProblem(error);
    } finally {
      setBusy(button, false);
    }
  }

  async function submitAuth(event) {
    event.preventDefault();
    const form = event.currentTarget;
    const button = form.querySelector('button[type="submit"]');
    const values = new FormData(form);
    const payload = {
      email: String(values.get("email")).trim(),
      password: String(values.get("password"))
    };
    setBusy(button, true);
    try {
      const data = await api("/auth/login", {
        method: "POST",
        body: JSON.stringify(payload)
      }, false);
      acceptSession(data);
      showToast(`Đăng nhập thành công với vai trò ${roles[state.role] || "đã xác thực"}.`);
      if (state.role === "Student") showScreen("student");
      else if (state.role === "Employer") showScreen("employer");
      else if (state.role === "Admin") showScreen("admin");
      else showScreen("jobs");
    } catch (error) {
      showProblem(error);
    } finally {
      setBusy(button, false);
    }
  }

  async function submitRegistration(event) {
    event.preventDefault();
    const form = event.currentTarget;
    const button = form.querySelector('button[type="submit"]');
    const values = new FormData(form);
    const accountType = String(values.get("accountType"));
    const payload = {
      email: String(values.get("email")).trim(),
      password: String(values.get("password")),
      fullName: String(values.get("fullName")).trim(),
      phoneNumber: String(values.get("phoneNumber")).trim(),
      accountType,
      companyName: accountType === "Employer" ? String(values.get("companyName") || "").trim() : null,
      taxCode: accountType === "Employer" ? String(values.get("taxCode") || "").trim() : null
    };
    setBusy(button, true);
    try {
      await api("/auth/register", {
        method: "POST",
        body: JSON.stringify(payload)
      }, false);
      byId("loginForm").elements.email.value = payload.email;
      selectAuthTab("login");
      showToast("Tạo tài khoản thành công. Đăng nhập để tiếp tục.");
    } catch (error) {
      showProblem(error);
    } finally {
      setBusy(button, false);
    }
  }

  function selectAuthTab(tab) {
    const login = tab === "login";
    byId("loginTab").classList.toggle("is-active", login);
    byId("registerTab").classList.toggle("is-active", !login);
    byId("loginTab").setAttribute("aria-selected", String(login));
    byId("registerTab").setAttribute("aria-selected", String(!login));
    byId("loginForm").hidden = !login;
    byId("registerForm").hidden = login;
  }

  async function logout() {
    const button = byId("logoutButton");
    setBusy(button, true, "Đang đăng xuất…");
    try {
      await api("/auth/refresh/logout", { method: "POST" }, false);
      showToast("Bạn đã đăng xuất an toàn.");
    } catch (error) {
      showProblem(error);
    } finally {
      state.accessToken = null;
      state.email = null;
      state.role = null;
      state.pendingJobId = null;
      updateSessionUi();
      showScreen("jobs");
      setBusy(button, false);
    }
  }

  function getJobFormPayload(form) {
    const values = new FormData(form);
    return {
      title: String(values.get("title")).trim(),
      description: String(values.get("description")).trim(),
      shiftType: String(values.get("shiftType")).trim(),
      salaryMin: Number(values.get("salaryMin")),
      salaryMax: Number(values.get("salaryMax")),
      workLocation: String(values.get("workLocation")).trim(),
      headcount: Number(values.get("headcount")),
      expireDate: toUtcIso(String(values.get("expireDate"))),
      submitForReview: values.get("submitForReview") === "on"
    };
  }

  async function submitEmployerJob(event) {
    event.preventDefault();
    if (!requireRole("Employer")) return;
    const form = event.currentTarget;
    const button = form.querySelector('button[type="submit"]');
    setBusy(button, true);
    try {
      const payload = getJobFormPayload(form);
      const jobId = form.elements.jobId.value;
      if (jobId) {
        await api(`/employer/jobs/${encodeURIComponent(jobId)}`, {
          method: "PUT",
          body: JSON.stringify(payload)
        });
        showToast("Tin đăng đã được cập nhật.");
      } else {
        await api("/employer/jobs", {
          method: "POST",
          body: JSON.stringify(payload)
        });
        showToast("Đã tạo tin. Tin sẽ chờ Admin kiểm duyệt trước khi công khai.");
      }
      resetEmployerForm();
      await loadEmployerJobs();
    } catch (error) {
      showProblem(error);
    } finally {
      setBusy(button, false);
    }
  }

  async function submitApplication(event) {
    event.preventDefault();
    if (!state.selectedJob || !requireRole("Student")) return;
    const form = event.currentTarget;
    const values = new FormData(form);
    const availableShifts = values.getAll("availableShifts").map(String);
    let cvUrl;
    try {
      cvUrl = new URL(String(values.get("cvUrl")).trim());
    } catch {
      showProblem(new Error("Liên kết CV không hợp lệ."));
      return;
    }
    if (cvUrl.protocol !== "https:") {
      showProblem(new Error("Liên kết CV phải sử dụng HTTPS."));
      return;
    }
    if (!availableShifts.length) {
      showProblem(new Error("Vui lòng chọn ít nhất một ca có thể làm."));
      return;
    }
    const button = form.querySelector('button[type="submit"]');
    setBusy(button, true);
    try {
      await api(`/jobs/${encodeURIComponent(state.selectedJob.id)}/apply`, {
        method: "POST",
        body: JSON.stringify({
          cvUrl: cvUrl.href,
          availableShifts,
          introductionMessage: String(values.get("introductionMessage") || "").trim() || null
        })
      });
      byId("applicationDialog").close();
      showToast("Ứng tuyển thành công. Hồ sơ hiện ở trạng thái Đã nộp.");
      await loadStudentApplications();
    } catch (error) {
      showProblem(error);
    } finally {
      setBusy(button, false);
    }
  }

  async function submitSchedule(event) {
    event.preventDefault();
    const form = event.currentTarget;
    const values = new FormData(form);
    const button = form.querySelector('button[type="submit"]');
    const startTimeValue = String(values.get("startTime"));
    if (new Date(startTimeValue).getTime() < Date.now() + 6 * 60 * 60 * 1000) {
      showProblem(new Error("BR-03: Lịch phỏng vấn cần cách hiện tại ít nhất 6 giờ."));
      return;
    }
    setBusy(button, true);
    try {
      const interview = await api(`/employer/applications/${encodeURIComponent(form.dataset.scheduleApplication)}/interviews`, {
        method: "POST",
        body: JSON.stringify({
          startTime: toUtcIso(startTimeValue),
          durationMins: Number(values.get("durationMins")),
          mode: String(values.get("mode")).toUpperCase(),
          locationOrLink: String(values.get("locationOrLink")).trim(),
          interviewerContact: String(values.get("interviewerContact") || "").trim() || null
        })
      });
      showToast(`Đã gửi lời mời phỏng vấn qua email. Liên kết hết hạn lúc ${formatDate(interview.expiresAt, true)}.`);
      const title = byId("applicationsTitle").textContent.replace(/^Ứng viên · /, "");
      const job = state.employerJobs.find((item) => item.id === state.activeJobId)
        || state.employerJobs.find((item) => item.title === title);
      if (job) await loadJobApplications(job.id, job.title);
    } catch (error) {
      showProblem(error);
    } finally {
      setBusy(button, false);
    }
  }

  async function submitApplicationRejection(event) {
    event.preventDefault();
    const form = event.currentTarget;
    const values = new FormData(form);
    const button = form.querySelector('button[type="submit"]');
    setBusy(button, true);
    try {
      await transitionApplication(form.dataset.transitionApplication, "Rejected", String(values.get("note")).trim());
    } catch (error) {
      showProblem(error);
    } finally {
      setBusy(button, false);
    }
  }

  async function submitRejectJob(event) {
    event.preventDefault();
    const form = event.currentTarget;
    const values = new FormData(form);
    const reason = String(values.get("rejectReason")).trim();
    if (reason.length < 15) {
      showProblem(new Error("BR-01: Lý do từ chối phải có tối thiểu 15 ký tự."));
      return;
    }
    const button = form.querySelector('button[type="submit"]');
    setBusy(button, true);
    try {
      await api(`/admin/jobs/${encodeURIComponent(String(values.get("jobId")))}/review`, {
        method: "PATCH",
        body: JSON.stringify({ action: "Reject", rejectReason: reason })
      });
      byId("rejectDialog").close();
      showToast("Đã từ chối tin và lưu lý do.");
      await loadModerationQueue();
    } catch (error) {
      showProblem(error);
    } finally {
      setBusy(button, false);
    }
  }

  async function approveJob(jobId) {
    await api(`/admin/jobs/${encodeURIComponent(jobId)}/review`, {
      method: "PATCH",
      body: JSON.stringify({ action: "Approve", rejectReason: null })
    });
    showToast("Đã duyệt tin. Tin đủ điều kiện sẽ xuất hiện trong tìm kiếm công khai.");
    await loadModerationQueue();
    await loadPublicJobs();
  }

  function closeDialog(button) {
    const dialog = byId(button.dataset.closeDialog);
    if (dialog?.open) dialog.close();
  }

  document.addEventListener("click", async (event) => {
    const target = event.target instanceof Element ? event.target : null;
    if (!target) return;
    const closeButton = target.closest("[data-close-dialog]");
    if (closeButton) {
      closeDialog(closeButton);
      return;
    }
    const nav = target.closest("[data-nav]");
    if (nav) {
      const targetScreen = nav.dataset.nav;
      if (targetScreen === "auth") {
        showScreen("auth");
        if (nav.dataset.authTab) selectAuthTab(nav.dataset.authTab);
      } else if (targetScreen === "student" && state.role !== "Student") {
        requireRole("Student");
      } else if (targetScreen === "employer" && state.role !== "Employer") {
        requireRole("Employer");
      } else if (targetScreen === "admin" && state.role !== "Admin") {
        requireRole("Admin");
      } else {
        showScreen(targetScreen);
      }
      return;
    }
    const action = target.closest("[data-action]");
    if (!action) return;
    try {
      if (action.dataset.action === "job-details") {
        const job = state.jobs.find((item) => item.id === action.dataset.jobId);
        if (job) openJobDetails(job);
      } else if (action.dataset.action === "apply-selected") {
        const job = state.selectedJob;
        byId("jobDialog").close();
        if (job) openApplication(job);
      } else if (action.dataset.action === "manage-applications") {
        if (!requireRole("Employer")) return;
        state.activeJobId = action.dataset.jobId;
        await loadJobApplications(action.dataset.jobId, action.dataset.jobTitle);
      } else if (action.dataset.action === "edit-job") {
        beginEditJob(action.dataset.jobId);
      } else if (action.dataset.action === "transition-app") {
        await transitionApplication(action.dataset.applicationId, action.dataset.targetStatus);
      } else if (action.dataset.action === "approve-job") {
        setBusy(action, true, "Đang duyệt…");
        await approveJob(action.dataset.jobId);
        setBusy(action, false);
      } else if (action.dataset.action === "reject-job") {
        byId("rejectForm").reset();
        byId("rejectForm").elements.jobId.value = action.dataset.jobId;
        byId("rejectDialog").showModal();
      }
    } catch (error) {
      showProblem(error);
      if (action.dataset.action === "approve-job") setBusy(action, false);
    }
  });

  byId("jobSearch").addEventListener("submit", (event) => {
    event.preventDefault();
    state.currentPage = 1;
    loadPublicJobs();
  });
  byId("previousPage").addEventListener("click", () => {
    if (state.currentPage > 1) {
      state.currentPage -= 1;
      loadPublicJobs();
    }
  });
  byId("nextPage").addEventListener("click", () => {
    if (state.currentPage < state.totalPages) {
      state.currentPage += 1;
      loadPublicJobs();
    }
  });
  byId("authButton").addEventListener("click", () => showScreen("auth"));
  byId("logoutButton").addEventListener("click", logout);
  byId("loginTab").addEventListener("click", () => selectAuthTab("login"));
  byId("registerTab").addEventListener("click", () => selectAuthTab("register"));
  byId("registerForm").elements.accountType.addEventListener("change", (event) => {
    const employer = event.currentTarget.value === "Employer";
    byId("employerFields").hidden = !employer;
    byId("employerFields").querySelectorAll("input").forEach((input) => {
      input.required = employer;
    });
  });
  byId("loginForm").addEventListener("submit", submitAuth);
  byId("registerForm").addEventListener("submit", submitRegistration);
  byId("applicationForm").addEventListener("submit", submitApplication);
  byId("employerJobForm").addEventListener("submit", submitEmployerJob);
  byId("cancelJobEdit").addEventListener("click", resetEmployerForm);
  byId("refreshEmployerJobs").addEventListener("click", () => loadEmployerJobs());
  byId("refreshModeration").addEventListener("click", () => loadModerationQueue());
  byId("closeApplications").addEventListener("click", () => {
    byId("applicationsPanel").hidden = true;
    state.activeJobId = null;
  });
  byId("interviewResponseForm").addEventListener("change", toggleInterviewResponseFields);
  byId("interviewResponseForm").addEventListener("submit", handleInterviewResponse);
  byId("rejectForm").addEventListener("submit", submitRejectJob);
  byId("dismissProblem").addEventListener("click", () => {
    byId("problemAlert").hidden = true;
  });
  document.addEventListener("submit", (event) => {
    const form = event.target;
    if (!(form instanceof HTMLFormElement)) return;
    if (form.dataset.scheduleApplication) {
      submitSchedule(event);
    } else if (form.dataset.transitionApplication) {
      submitApplicationRejection(event);
    }
  });

  byId("currentYear").textContent = String(new Date().getFullYear());
  const accountTypeSelect = byId("registerForm").elements.accountType;
  byId("employerFields").hidden = accountTypeSelect.value !== "Employer";
  byId("employerFields").querySelectorAll("input").forEach((input) => {
    input.required = accountTypeSelect.value === "Employer";
  });
  byId("interviewScreen").classList.remove("is-active");

  (async () => {
    await loadInterviewFromLink();
    if (!state.interviewToken) {
      await refreshSession();
      showScreen("jobs");
    }
    await loadPublicJobs();
  })();
})();
