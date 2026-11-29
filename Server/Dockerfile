FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY Shared/ Shared/
COPY Server/ Server/

RUN dotnet publish Server/PPGT.Server.csproj -c Release -r linux-x64 --self-contained false -o /app

FROM mcr.microsoft.com/dotnet/runtime:8.0
WORKDIR /app
COPY --from=build /app .

ENV PPGT_BIND=0.0.0.0 \
    PPGT_PORT=7777 \
    PPGT_UDP_PORT=7777 \
    PPGT_MAX_ROOMS=64 \
    PPGT_STRICT_VERSION=true

EXPOSE 7777/tcp 7777/udp
ENTRYPOINT ["dotnet", "PPGT.Server.dll"]
