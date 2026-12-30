#!/bin/sh
# Creates the bucket of the application, then exits. Safe to run again on existing data.
set -eu

# The secret goes through a file descriptor, because arguments are visible in the list of processes.
status=$(printf 'user = "%s:%s"\n' "$FILES_ACCESS_KEY" "$FILES_SECRET_KEY" |
    curl --silent --show-error --max-time 10 --output /tmp/answer --write-out '%{http_code}' \
        --aws-sigv4 "aws:amz:us-east-1:s3" --config - --request PUT "$FILES_URL/$FILES_BUCKET")

case "$status" in
    200) echo "The bucket $FILES_BUCKET is ready." ;;
    409) echo "The bucket $FILES_BUCKET is already there." ;;
    *)
        echo "The bucket $FILES_BUCKET was not created, HTTP $status:" >&2
        cat /tmp/answer >&2
        exit 1
        ;;
esac
