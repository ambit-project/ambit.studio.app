# syntax=docker/dockerfile:1
# One file for all services: docker build --target gateway | crm | delivery | seed
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/Studio.Shared/Studio.Shared.csproj src/Studio.Shared/
COPY src/Studio.Gateway/Studio.Gateway.csproj src/Studio.Gateway/
COPY src/Studio.Crm.Api/Studio.Crm.Api.csproj src/Studio.Crm.Api/
COPY src/Studio.Delivery.Api/Studio.Delivery.Api.csproj src/Studio.Delivery.Api/
COPY src/Studio.Seed/Studio.Seed.csproj src/Studio.Seed/
RUN for project in Gateway Crm.Api Delivery.Api Seed; do dotnet restore src/Studio.$project || exit 1; done
COPY src/ src/
RUN for project in Gateway Crm.Api Delivery.Api Seed; do \
        dotnet publish src/Studio.$project -c Release --no-restore -o /out/$project /p:UseAppHost=false || exit 1; \
    done

FROM node:24-alpine AS web
WORKDIR /web
COPY web/package.json web/yarn.lock web/.yarnrc.yml ./
RUN corepack enable && yarn install --immutable
COPY web/ ./
RUN yarn build

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app
USER $APP_UID
EXPOSE 8080
# The image has neither curl nor wget.
HEALTHCHECK --interval=5s --timeout=3s --start-period=60s --start-interval=1s --retries=5 \
    CMD ["bash", "-c", "exec 3<>/dev/tcp/127.0.0.1/8080 && printf 'GET /health/ready HTTP/1.0\\r\\n\\r\\n' >&3 && grep -q Healthy <&3"]

FROM runtime AS gateway
COPY --from=build /out/Gateway .
COPY --from=web /web/dist wwwroot/
ENTRYPOINT ["dotnet", "Studio.Gateway.dll"]

FROM runtime AS crm
COPY --from=build /out/Crm.Api .
ENTRYPOINT ["dotnet", "Studio.Crm.Api.dll"]

FROM runtime AS delivery
COPY --from=build /out/Delivery.Api .
ENTRYPOINT ["dotnet", "Studio.Delivery.Api.dll"]

# Adds sample data and exits.
FROM runtime AS seed
HEALTHCHECK NONE
COPY --from=build /out/Seed .
ENTRYPOINT ["dotnet", "Studio.Seed.dll"]
