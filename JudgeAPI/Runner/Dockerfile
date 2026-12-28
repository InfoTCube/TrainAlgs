# Image every submission is compiled and run in. Build: docker build -t trainalgs-runner JudgeAPI/Runner
FROM mcr.microsoft.com/dotnet/sdk:10.0
RUN apt-get update \
 && apt-get install -y --no-install-recommends g++ python3 time \
 && rm -rf /var/lib/apt/lists/*
COPY csharp /opt/csharp
# Call the compiler directly: no project file, no NuGet, and the reference list is ready up front.
RUN ls /usr/share/dotnet/packs/Microsoft.NETCore.App.Ref/*/ref/net*/*.dll \
  | sed 's/^/-r:/' > /opt/csharp/references.rsp \
 && ln -s /usr/share/dotnet/sdk/*/Roslyn/bincore/csc.dll /opt/csharp/csc.dll
# Nothing may be written outside /tmp, and running out of memory should end in a kill, not in a catchable exception.
ENV DOTNET_EnableDiagnostics=0 DOTNET_GCHeapHardLimitPercent=0x64
USER nobody
