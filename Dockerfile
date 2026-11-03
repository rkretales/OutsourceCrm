# One image serves the API and the built React app from the same origin.
# Run `outsourcecrm migrate` (same image, args: migrate) before starting a new version.

FROM node:24-alpine AS web
WORKDIR /web
COPY src/web/package.json src/web/package-lock.json ./
RUN npm ci
COPY src/web/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/OutsourceCrm.ServiceDefaults/OutsourceCrm.ServiceDefaults.csproj src/OutsourceCrm.ServiceDefaults/
COPY src/OutsourceCrm.Api/OutsourceCrm.Api.csproj src/OutsourceCrm.Api/
RUN dotnet restore src/OutsourceCrm.Api/OutsourceCrm.Api.csproj
COPY src/OutsourceCrm.ServiceDefaults/ src/OutsourceCrm.ServiceDefaults/
COPY src/OutsourceCrm.Api/ src/OutsourceCrm.Api/
# The OpenAPI document is generated for the web app's types during development and CI, not in the image.
RUN dotnet publish src/OutsourceCrm.Api/OutsourceCrm.Api.csproj --configuration Release --no-restore --output /app -p:OpenApiGenerateDocuments=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled
WORKDIR /app
COPY --from=api /app ./
COPY --from=web /web/dist ./wwwroot
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "OutsourceCrm.Api.dll"]
