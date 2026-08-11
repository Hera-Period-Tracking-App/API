FROM python:3.12-slim

WORKDIR /app

# Build the sqlite-web runtime from a standard Python base so the entrypoint
# is consistent across Docker Desktop/WSL environments.
RUN pip install --no-cache-dir sqlite-web

EXPOSE 8080

CMD ["sqlite_web", "/data/hera.db", "--read-only", "--host=0.0.0.0", "--port=8080"]
