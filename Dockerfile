FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/JobHub.Domain/JobHub.Domain.csproj", "src/JobHub.Domain/"]
COPY ["src/JobHub.Application/JobHub.Application.csproj", "src/JobHub.Application/"]
COPY ["src/JobHub.Infrastructure/JobHub.Infrastructure.csproj", "src/JobHub.Infrastructure/"]
COPY ["src/JobHub.WebApi/JobHub.WebApi.csproj", "src/JobHub.WebApi/"]
RUN dotnet restore "src/JobHub.WebApi/JobHub.WebApi.csproj"

COPY . .
RUN dotnet publish "src/JobHub.WebApi/JobHub.WebApi.csproj" \
    --configuration Release \
    --no-restore \
    --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_HTTP_PORTS=8080
COPY --from=build /app/publish .
RUN mkdir -p /home/app/.aspnet/DataProtection-Keys \
    && chown -R $APP_UID:$APP_UID /home/app/.aspnet
USER $APP_UID
ENTRYPOINT ["dotnet", "JobHub.WebApi.dll"]
