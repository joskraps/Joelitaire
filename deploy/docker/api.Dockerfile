FROM mcr.microsoft.com/dotnet/sdk:10.0.302 AS build
WORKDIR /source
ARG TARGETARCH
COPY global.json .editorconfig ./
COPY licenses/nuget-runtime-notices.txt licenses/
COPY deploy/docker/verify-dotnet-release-dependencies.sh /source/verify-dotnet-release-dependencies.sh
COPY src/Directory.Build.props src/
COPY src/Foundations src/Foundations
COPY src/Modules src/Modules
COPY src/Host/Joelitaire.Migrations.SqlServer src/Host/Joelitaire.Migrations.SqlServer
COPY src/Host/Joelitaire.Api src/Host/Joelitaire.Api
RUN dotnet publish src/Host/Joelitaire.Api -c Release -a "$TARGETARCH" --self-contained false -o /publish /p:UseAppHost=false
RUN sh /source/verify-dotnet-release-dependencies.sh /publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /publish .
ENV ASPNETCORE_HTTP_PORTS=8080
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Joelitaire.Api.dll"]
