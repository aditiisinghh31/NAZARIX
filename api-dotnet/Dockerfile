# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json Nazarix.sln Directory.Build.props ./
COPY src/Nazarix.Domain/Nazarix.Domain.csproj src/Nazarix.Domain/
COPY src/Nazarix.Application/Nazarix.Application.csproj src/Nazarix.Application/
COPY src/Nazarix.Infrastructure/Nazarix.Infrastructure.csproj src/Nazarix.Infrastructure/
COPY src/Nazarix.Api/Nazarix.Api.csproj src/Nazarix.Api/

RUN dotnet restore src/Nazarix.Api/Nazarix.Api.csproj

COPY src/ src/
RUN dotnet publish src/Nazarix.Api/Nazarix.Api.csproj -c Release -o /app/publish --no-restore

# Runtime stage (includes Noto Devanagari fonts for Hindi PDFs + Tesseract OCR eng/hin)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

RUN apt-get update \
    && apt-get install -y --no-install-recommends \
        fonts-noto-core \
        tesseract-ocr \
        tesseract-ocr-eng \
        tesseract-ocr-hin \
        curl \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

RUN mkdir -p /app/Logs && chown -R app:app /app
USER app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

HEALTHCHECK --interval=15s --timeout=5s --retries=3 --start-period=15s \
  CMD sh -c 'curl -fsS "http://localhost:${PORT:-8080}/api/v1/health" || exit 1'

ENTRYPOINT ["sh", "-c", "exec dotnet Nazarix.Api.dll --urls \"http://+:${PORT:-8080}\""]
