#!/bin/sh
# Arranque del contenedor: aplica migraciones pendientes y levanta la API.
# Si DATABASE_URL viene en formato URI (postgres://usuario:clave@host:puerto/base, como lo entrega Render)
# y no se definió ConnectionStrings__TestRH, se convierte al formato clave=valor que entiende Npgsql.
set -e

if [ -z "$ConnectionStrings__TestRH" ] && [ -n "$DATABASE_URL" ]; then
  resto="${DATABASE_URL#*://}"
  credenciales="${resto%%@*}"
  servidor="${resto#*@}"
  usuario="${credenciales%%:*}"
  clave="${credenciales#*:}"
  hostpuerto="${servidor%%/*}"
  base="${servidor#*/}"
  base="${base%%\?*}"
  host="${hostpuerto%%:*}"
  puerto="5432"
  case "$hostpuerto" in *:*) puerto="${hostpuerto#*:}" ;; esac
  export ConnectionStrings__TestRH="Host=$host;Port=$puerto;Database=$base;Username=$usuario;Password=$clave;SSL Mode=${DB_SSL_MODE:-Prefer}"
fi

if [ -z "$ConnectionStrings__TestRH" ]; then
  echo "Falta ConnectionStrings__TestRH o DATABASE_URL." >&2
  exit 1
fi

./efbundle --connection "$ConnectionStrings__TestRH"
exec dotnet TestRH.Api.dll
