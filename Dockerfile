# syntax=docker/dockerfile:1
# One file for all services: docker build --target gateway | crm | delivery | billing | jobs | seed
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
COPY src/Seed/Studio.Seed/Studio.Seed.csproj src/Seed/Studio.Seed/
RUN for project in App.Gateway/Studio.Gateway App.Crm/Studio.Crm.Api App.Delivery/Studio.Delivery.Api App.Billing/Studio.Billing.Api App.Jobs/Studio.Jobs.Worker Seed/Studio.Seed; do dotnet restore src/$project || exit 1; done
COPY src/ src/
RUN for project in App.Gateway/Studio.Gateway App.Crm/Studio.Crm.Api App.Delivery/Studio.Delivery.Api App.Billing/Studio.Billing.Api App.Jobs/Studio.Jobs.Worker Seed/Studio.Seed; do \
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

# Adds sample data and exits.
FROM runtime AS seed
HEALTHCHECK NONE
COPY --from=build /out/Studio.Seed .
ENTRYPOINT ["dotnet", "Studio.Seed.dll"]
