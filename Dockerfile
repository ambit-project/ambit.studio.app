# syntax=docker/dockerfile:1
# One file for all services: docker build --target gateway | crm | delivery | billing | jobs | mcp | pdf | seed
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/Shared/App.Files/App.Files.csproj src/Shared/App.Files/
COPY src/Shared/App.SqlContract/App.SqlContract.csproj src/Shared/App.SqlContract/
COPY src/Shared/Studio.Shared/Studio.Shared.csproj src/Shared/Studio.Shared/
COPY src/App.Gateway/Studio.Gateway/Studio.Gateway.csproj src/App.Gateway/Studio.Gateway/
COPY src/App.Crm/Studio.Crm.Api/Studio.Crm.Api.csproj src/App.Crm/Studio.Crm.Api/
COPY src/App.Delivery/Studio.Delivery.Api/Studio.Delivery.Api.csproj src/App.Delivery/Studio.Delivery.Api/
COPY src/App.Billing/Studio.Billing.Api/Studio.Billing.Api.csproj src/App.Billing/Studio.Billing.Api/
COPY src/App.Jobs/Studio.Jobs.Worker/Studio.Jobs.Worker.csproj src/App.Jobs/Studio.Jobs.Worker/
COPY src/App.Mcp/Studio.Mcp/Studio.Mcp.csproj src/App.Mcp/Studio.Mcp/
COPY src/App.Pdf/Studio.Pdf/Studio.Pdf.csproj src/App.Pdf/Studio.Pdf/
COPY src/Seed/Studio.Seed/Studio.Seed.csproj src/Seed/Studio.Seed/
RUN for project in App.Gateway/Studio.Gateway App.Crm/Studio.Crm.Api App.Delivery/Studio.Delivery.Api App.Billing/Studio.Billing.Api App.Jobs/Studio.Jobs.Worker App.Mcp/Studio.Mcp App.Pdf/Studio.Pdf Seed/Studio.Seed; do dotnet restore src/$project || exit 1; done
COPY src/ src/
RUN for project in App.Gateway/Studio.Gateway App.Crm/Studio.Crm.Api App.Delivery/Studio.Delivery.Api App.Billing/Studio.Billing.Api App.Jobs/Studio.Jobs.Worker App.Mcp/Studio.Mcp App.Pdf/Studio.Pdf Seed/Studio.Seed; do \
        dotnet publish src/$project -c Release --no-restore -o /out/$(basename $project) /p:UseAppHost=false || exit 1; \
    done

FROM node:24-alpine AS web
WORKDIR /web
COPY web/package.json web/yarn.lock web/.yarnrc.yml ./
RUN corepack enable && yarn install --immutable
COPY web/ ./
# Fills the sign-in page of a demonstration. Everybody who opens the page can read them.
ARG VITE_SIGN_IN_LOGIN VITE_SIGN_IN_PASSWORD
RUN yarn build

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app
USER $APP_UID
EXPOSE 8080
# The image has neither curl nor wget. A service that is only degraded still answers 200.
HEALTHCHECK --interval=5s --timeout=3s --start-period=60s --start-interval=1s --retries=5 \
    CMD ["bash", "-c", "exec 3<>/dev/tcp/127.0.0.1/8080 && printf 'GET /health/ready HTTP/1.0\\r\\n\\r\\n' >&3 && grep -q ' 200 ' <&3"]

FROM runtime AS gateway
COPY --from=build /out/Studio.Gateway .
COPY --from=web /web/dist wwwroot/
ENTRYPOINT ["dotnet", "Studio.Gateway.dll"]

FROM runtime AS crm
COPY --from=build /out/Studio.Crm.Api .
ENTRYPOINT ["dotnet", "Studio.Crm.Api.dll"]

FROM runtime AS delivery
COPY --from=build /out/Studio.Delivery.Api .
ENTRYPOINT ["dotnet", "Studio.Delivery.Api.dll"]

FROM runtime AS billing
COPY --from=build /out/Studio.Billing.Api .
ENTRYPOINT ["dotnet", "Studio.Billing.Api.dll"]

FROM runtime AS jobs
COPY --from=build /out/Studio.Jobs.Worker .
ENTRYPOINT ["dotnet", "Studio.Jobs.Worker.dll"]

FROM runtime AS mcp
COPY --from=build /out/Studio.Mcp .
ENTRYPOINT ["dotnet", "Studio.Mcp.dll"]

# Draws PDF from HTML: https://github.com/nforst/fagus, under MIT or Apache 2.0.
FROM scratch AS fagus-amd64
ADD --chmod=755 --checksum=sha256:cc6d340086f45ad13d7b1f2d6a1dbce5aa8d73ea8b2537a50cef400373a87f01 \
    https://github.com/nforst/fagus/releases/download/v1.5.1/fagus-x86_64-unknown-linux-musl /fagus

FROM scratch AS fagus-arm64
ADD --chmod=755 --checksum=sha256:053142c370ada09d04254e5ea436d14ca552130ac1919d1f2358a6c2480a6a9b \
    https://github.com/nforst/fagus/releases/download/v1.5.1/fagus-aarch64-unknown-linux-musl /fagus

# Alone, because the tests take it from here too.
FROM fagus-${TARGETARCH} AS fagus
ADD --chmod=644 --checksum=sha256:cfc7749b96f63bd31c3c42b5c471bf756814053e847c10f3eb003417bc523d30 \
    https://raw.githubusercontent.com/nforst/fagus/v1.5.1/LICENSE-APACHE /fagus-LICENSE

FROM runtime AS pdf
COPY --from=fagus /fagus /fagus-LICENSE /usr/local/bin/
COPY --from=build /out/Studio.Pdf .
ENTRYPOINT ["dotnet", "Studio.Pdf.dll"]

# Adds sample data and exits.
FROM runtime AS seed
HEALTHCHECK NONE
COPY --from=build /out/Studio.Seed .
ENTRYPOINT ["dotnet", "Studio.Seed.dll"]
