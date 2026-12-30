# Liquibase with the changelog inside. Liquibase 5 has no drivers, so the one for PostgreSQL is added here.
FROM liquibase/liquibase:5.0.4
RUN lpm add postgresql --global
WORKDIR /liquibase/workspace
COPY --chown=1001:1001 changelog.yaml ./
COPY --chown=1001:1001 changelog/ ./changelog/
