FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:11.0.100-alpine3.24 AS build
ARG TARGETARCH

# The runner is compiled to native code (see the .csproj), and the native compiler needs a C toolchain to link it
RUN apk add --no-cache clang build-base zlib-dev

WORKDIR /tmp

# Pre-install packages for offline usage. The last line downloads the ReadyToRun compiler and
# the runtime pack that it needs, which bin/build-shapes.sh uses to precompile each shape's dependencies.
RUN dotnet new console && \
    dotnet add package Exercism.Tests --version 0.1.0-beta1 && \
    dotnet add package Exercism.Tests.xunit.v3 --version 0.1.0-beta1 && \
    dotnet add package FakeItEasy --version 6.2.1 && \
    dotnet add package FsCheck --version 3.1.0 && \
    dotnet add package FsCheck --version 3.3.2 && \
    dotnet add package FsCheck.Xunit.v3 --version 3.3.2 && \
    dotnet add package Microsoft.NET.Test.Sdk --version 17.12.0 && \
    dotnet add package Microsoft.NET.Test.Sdk --version 18.3.0 && \
    dotnet add package Microsoft.NET.Test.Sdk --version 18.11.1 && \
    dotnet add package Microsoft.Reactive.Testing --version 5.0.0 && \
    dotnet add package Sprache --version 2.3.1 && \
    dotnet add package Superpower --version 3.1.0 && \
    dotnet add package xunit.v3 --version 1.1.0 && \
    dotnet add package xunit.v3 --version 3.2.2 && \
    dotnet add package xunit.v3.mtp-off --version 4.0.3 && \
    dotnet add package xunit.runner.visualstudio --version 3.0.1 && \
    dotnet add package xunit.runner.visualstudio --version 3.1.5 && \
    dotnet add package xunit.runner.visualstudio --version 4.0.1 && \
    dotnet add package BenchmarkDotNet --version 0.14.0 && \
    dotnet add package Microsoft.Extensions.TimeProvider.Testing --version 9.2.0 && \
    dotnet restore -a $TARGETARCH -p:PublishReadyToRun=true

WORKDIR /app

# Copy csproj and restore as distinct layers
COPY src/Exercism.TestRunner.CSharp/Exercism.TestRunner.CSharp.csproj ./
RUN dotnet restore -a $TARGETARCH

# Copy everything else and build
COPY src/Exercism.TestRunner.CSharp/ ./
RUN dotnet publish -a $TARGETARCH --output /opt/test-runner --no-restore

# Slim the pre-installed NuGet cache before it is copied into the runtime image.
# Restore from the global packages folder uses the extracted files, so the .nupkg
# archives and foreign-platform Capstone natives (a BenchmarkDotNet disassembly
# dependency) are redundant. The build-only crossgen2 tool moves out of the cache,
# so that only the shape build below sees it. The native compiler's packages are only
# needed for the publish above.
RUN find /root/.nuget/packages -type f \( -name '*.nupkg' -o -name '*.snupkg' \) -delete && \
    find /root/.nuget/packages/gee.external.capstone -type d \( -name 'win-*' -o -name 'osx-*' -o -name 'linux-x86' -o -name 'linux-arm' \) -prune -exec rm -rf {} + && \
    mkdir /crossgen2 && mv /root/.nuget/packages/microsoft.netcore.app.crossgen2.* /crossgen2/ && \
    rm -rf /root/.nuget/packages/*ilcompiler* /root/.nuget/packages/microsoft.netcore.app.runtime.nativeaot.*

# Build runtime image
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:11.0.100-alpine3.24 AS runtime

ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false
ENV DOTNET_ROLL_FORWARD=Major
ENV DOTNET_NOLOGO=true
ENV DOTNET_CLI_TELEMETRY_OPTOUT=true

# RUN apk add --no-cache icu-libs icu-data-full tzdata
WORKDIR /opt/test-runner

COPY --from=build /opt/test-runner/ .
COPY --from=build /usr/local/bin/ /usr/local/bin/
COPY --from=build /root/.nuget/packages/ /root/.nuget/packages/

COPY run.sh bin/

# Build a template project for each known project shape, for the runner's fast path.
# The shapes and the build script are mounted for this step only, so that the image keeps
# just what the fast path needs from each build.
RUN --mount=type=bind,from=build,source=/crossgen2,target=/crossgen2 \
    --mount=type=bind,source=shapes,target=/tmp/shapes \
    --mount=type=bind,source=bin/build-shapes.sh,target=/tmp/build-shapes.sh \
    cp -R /tmp/shapes shapes && sh /tmp/build-shapes.sh

ENTRYPOINT ["sh", "/opt/test-runner/bin/run.sh"]
