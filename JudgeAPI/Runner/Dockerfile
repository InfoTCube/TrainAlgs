# Image every submission is compiled and run in. Build: docker build -t trainalgs-runner JudgeAPI/Runner
FROM debian:trixie-slim
RUN apt-get update \
 && apt-get install -y --no-install-recommends g++ python3 time \
 && rm -rf /var/lib/apt/lists/*
USER nobody
