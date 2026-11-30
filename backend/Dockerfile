# Imagen de la API para Render (o cualquier host de contenedores).
# Build: docker build -t testrh-api backend/
# Las migraciones se empaquetan como bundle de EF Core y se aplican al arrancar (docker-entrypoint.sh).

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY dotnet-tools.json ./
RUN dotnet tool restore
COPY src/ src/
RUN dotnet publish src/TestRH.Api/TestRH.Api.csproj -c Release -o /app/publish \
 && dotnet ef migrations bundle \
      --project src/TestRH.Infrastructure \
      --startup-project src/TestRH.Api \
      --configuration Release \
      --self-contained -r linux-x64 \
      --output /app/efbundle

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish ./
COPY --from=build /app/efbundle ./efbundle
COPY docker-entrypoint.sh ./
RUN chmod +x ./efbundle ./docker-entrypoint.sh
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["./docker-entrypoint.sh"]
