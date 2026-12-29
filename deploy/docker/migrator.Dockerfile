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
COPY src/Host/Joelitaire.DbMigrator src/Host/Joelitaire.DbMigrator
RUN dotnet publish src/Host/Joelitaire.DbMigrator -c Release -a "$TARGETARCH" --self-contained false -o /publish /p:UseAppHost=false
RUN sh /source/verify-dotnet-release-dependencies.sh /publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "Joelitaire.DbMigrator.dll"]
CMD ["apply"]
