# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:8.0.404 AS build
WORKDIR /src
# Copy manifest trước để layer restore được cache khi chỉ sửa source.
COPY OrderFlow.sln ./
COPY src/OrderFlow.Api/OrderFlow.Api.csproj src/OrderFlow.Api/
COPY tests/OrderFlow.Tests/OrderFlow.Tests.csproj tests/OrderFlow.Tests/
RUN dotnet restore
COPY . .
RUN dotnet publish src/OrderFlow.Api -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0.11 AS runtime
WORKDIR /app
COPY --from=build /app .
# Image aspnet 8 có sẵn user `app` (non-root).
USER app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
# Image không có curl/wget: dùng bash /dev/tcp gửi GET /health.
HEALTHCHECK --interval=30s --timeout=5s --start-period=30s --retries=3 \
  CMD ["bash", "-c", "exec 3<>/dev/tcp/127.0.0.1/8080 && printf 'GET /health HTTP/1.0\\r\\nHost: localhost\\r\\n\\r\\n' >&3 && head -n1 <&3 | grep -q ' 200 '"]
ENTRYPOINT ["dotnet", "OrderFlow.Api.dll"]
