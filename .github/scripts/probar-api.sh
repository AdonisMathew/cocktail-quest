#!/usr/bin/env bash
# Prueba la API de punta a punta contra una base real, como la usaría la app.
# Crea un usuario de prueba: es para la CI, con una base que se tira, NO para producción.
#
# Uso: probar-api.sh http://localhost:8080 backend/CocktailQuest.Api/Content/contenido.json
set -euo pipefail

URL="$1"
CONTENIDO="$2"
TMP="$(mktemp -d)"

fallar() { echo "❌ $1"; exit 1; }
ok() { echo "✅ $1"; }

# pedir METODO RUTA CODIGO_ESPERADO [JSON]: deja la respuesta en $TMP/respuesta.json
pedir() {
  local metodo="$1" ruta="$2" esperado="$3" cuerpo="${4:-}"
  local opciones=(-sS -o "$TMP/respuesta.json" -w '%{http_code}' -X "$metodo" "$URL$ruta")
  [[ -n "${TOKEN:-}" ]] && opciones+=(-H "Authorization: Bearer $TOKEN")
  [[ -n "$cuerpo" ]] && opciones+=(-H "Content-Type: application/json" -d "$cuerpo")

  local codigo
  codigo="$(curl "${opciones[@]}")"
  if [[ "$codigo" != "$esperado" ]]; then
    cat "$TMP/respuesta.json"
    fallar "$metodo $ruta devolvió $codigo y esperaba $esperado"
  fi
}
leer() { jq -r "$1" "$TMP/respuesta.json"; }

# 1. Esperar a que arranque.
curl -sSf --retry 30 --retry-delay 1 --retry-all-errors "$URL/health" > /dev/null
ok "La API está viva"

# 2. Swagger es solo para desarrollo.
pedir GET /swagger/v1/swagger.json 404
ok "Swagger está apagado"

# 3. Registro y login.
pedir POST /api/auth/login 401 '{"email":"nadie@example.com","password":"no-existe-123"}'
pedir POST /api/auth/registro 201 '{"nombreUsuario":"prueba_ci","email":"prueba@example.com","password":"Negroni-de-prueba-1"}'
pedir POST /api/auth/registro 409 '{"nombreUsuario":"PRUEBA_CI","email":"otra@example.com","password":"Negroni-de-prueba-1"}'
pedir POST /api/auth/login 200 '{"email":"prueba@example.com","password":"Negroni-de-prueba-1"}'
TOKEN="$(leer .token)"
ok "Registro y login"

# 4. El contenido inicial está cargado una sola vez.
pedir GET /api/modulos 200
esperadas="$(jq '[.modulos[].lecciones[]] | length' "$CONTENIDO")"
[[ "$(leer '[.[].lecciones[]] | length')" == "$esperadas" ]] || fallar "Esperaba $esperadas lecciones"
LECCION="$(leer '.[0].lecciones[0].id')"
ok "Hay $esperadas lecciones"

pedir GET /api/categorias 200
pedir GET "/api/cocteles?busqueda=gin" 200
[[ "$(leer length)" -gt 0 ]] || fallar "La búsqueda por ingrediente no encontró nada"
pedir GET /api/cocteles 200
cocteles="$(leer length)"
[[ "$cocteles" -gt 0 ]] || fallar "No hay cócteles"
pedir GET "/api/cocteles/$(leer '.[0].id')" 200
[[ "$(leer '.ingredientes | length')" -ge 2 ]] || fallar "El cóctel no tiene ingredientes"
ok "Hay $cocteles cócteles"

# 5. Rendir un quiz con todo bien. La API no dice cuál es la correcta, así que sale del JSON.
pedir GET "/api/lecciones/$LECCION" 200
XP="$(leer .xpRecompensa)"
jq --slurpfile contenido "$CONTENIDO" '
  ([$contenido[0].modulos[].lecciones[].preguntas[]
    | {key: .enunciado, value: (.opciones[] | select(.esCorrecta) | .texto)}] | from_entries) as $correctas
  | {respuestas: [.preguntas[] | {
      preguntaId: .id,
      opcionId: (.enunciado as $e | .opciones[] | select(.texto == $correctas[$e]) | .id)
    }]}' "$TMP/respuesta.json" > "$TMP/quiz.json"

# Cinco veces a la vez, como un doble toque en el botón: la XP se gana una sola vez.
for i in 1 2 3 4 5; do
  curl -sS -o "$TMP/quiz-$i.json" -w '%{http_code}\n' -X POST "$URL/api/lecciones/$LECCION/quiz" \
    -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
    -d @"$TMP/quiz.json" > "$TMP/codigo-$i" &
done
wait
cat "$TMP"/codigo-* | sort | uniq -c
[[ "$(cat "$TMP"/codigo-* | grep -c '^200$')" == 5 ]] || { cat "$TMP"/quiz-*.json; fallar "Algún quiz no devolvió 200"; }
[[ "$(jq -s 'all(.puntaje == 100)' "$TMP"/quiz-*.json)" == true ]] || fallar "Con todo bien, el puntaje tiene que ser 100"
ganada="$(jq -s 'map(.xpGanada) | add' "$TMP"/quiz-*.json)"
[[ "$ganada" == "$XP" ]] || fallar "Entre los 5 quizzes se ganaron $ganada XP y la lección da $XP"

pedir GET /api/usuarios/me/progreso 200
[[ "$(leer .xp)" == "$XP" && "$(leer .leccionesCompletadas)" == 1 ]] || { cat "$TMP/respuesta.json"; fallar "El progreso guardado no coincide"; }
ok "Cinco quizzes a la vez: $XP XP, una sola vez"

# 6. El límite de intentos: 40 contraseñas mal desde una misma IP, cambiando la que dice el cliente.
#    El último valor de la cabecera es el que en producción agrega Azure.
probar_login() {
  curl -sS -o /dev/null -w '%{http_code}\n' "$URL/api/auth/login" -H "X-Forwarded-For: $1" \
    -H "Content-Type: application/json" -d '{"email":"prueba@example.com","password":"no-es-esta-123"}'
}
for i in {1..40}; do probar_login "198.51.100.$i, 203.0.113.50"; done > "$TMP/intentos"
sort "$TMP/intentos" | uniq -c
[[ "$(grep -c '^401$' "$TMP/intentos")" -ge 20 ]] || fallar "Tiene que dejar equivocarse 20 veces"
[[ "$(tail -1 "$TMP/intentos")" == 429 ]] || fallar "No frenó los intentos de login"
[[ "$(probar_login 203.0.113.51)" == 401 ]] || fallar "El límite de una IP frenó a otra"
ok "Los intentos de login tienen límite"

echo "🍸 Todo bien"
