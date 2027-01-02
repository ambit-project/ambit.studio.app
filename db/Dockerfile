# Liquibase with the changelog inside. Liquibase 5 has no drivers, so the one for PostgreSQL is added here.
FROM liquibase/liquibase:5.0.4
RUN lpm add postgresql --global
WORKDIR /liquibase/workspace
COPY --chown=1001:1001 changelog.yaml rights-header.sql ./
COPY --chown=1001:1001 changelog/ ./changelog/
# All rights in one file that runs last in every migration, because a restored backup has none. rights-header.sql says more.
# A statement starts at the beginning of a line and ends with a semicolon at the end of one. Files in tables/ are left out.
RUN find changelog -name '*.sql' -not -path '*/tables/*' -not -path 'changelog/rights/*' | LC_ALL=C sort > /tmp/files \
    && xargs awk '/^(grant|alter default privileges) / { on = 1 } on { print } /;[ \t]*$/ { on = 0 }' < /tmp/files > /tmp/grants \
    && test -s /tmp/grants \
    && cat rights-header.sql /tmp/grants > changelog/rights/rights.sql
