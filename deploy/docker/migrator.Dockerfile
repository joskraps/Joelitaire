FROM mcr.microsoft.com/dotnet/sdk:10.0.302@sha256:72dd743782f2ae7e5476fd64f6a460045e3998dc862218b80e6944cba79a01b0 AS build
WORKDIR /source
ARG TARGETARCH
COPY global.json .editorconfig ./
COPY licenses/nuget-runtime-notices.txt licenses/
COPY deploy/docker/verify-dotnet-release-dependencies.sh /source/verify-dotnet-release-dependencies.sh
COPY src/Directory.Build.props src/
COPY src/Host/LocalConfiguration.cs src/Host/
COPY src/Foundations src/Foundations
COPY src/Modules src/Modules
COPY src/Host/Joelitaire.Migrations.SqlServer src/Host/Joelitaire.Migrations.SqlServer
COPY src/Host/Joelitaire.Api src/Host/Joelitaire.Api
COPY src/Host/Joelitaire.DbMigrator src/Host/Joelitaire.DbMigrator
RUN dotnet publish src/Host/Joelitaire.DbMigrator -c Release -a "$TARGETARCH" --self-contained false -o /publish /p:UseAppHost=false
RUN sh /source/verify-dotnet-release-dependencies.sh /publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0@sha256:482bca7e7729e4a3231f67968b91a9ae167943e8d9f1c9b3e8f4ec0216c3afeb
WORKDIR /app
COPY --from=build /publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "Joelitaire.DbMigrator.dll"]
CMD ["apply"]
