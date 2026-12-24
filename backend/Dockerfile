# Receta de la imagen de la API. Se arma desde la carpeta backend/:
#   docker build -t cocktailquest-api backend

# ---------- Etapa 1: compilar ----------
# Esta imagen trae el SDK completo de .NET. Es pesada y no se publica: solo se usa acá.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS compilar
WORKDIR /src

# Primero solo el .csproj: Docker guarda cada paso, así que mientras no cambien
# los paquetes no los vuelve a descargar en cada compilación.
COPY CocktailQuest.Api/CocktailQuest.Api.csproj CocktailQuest.Api/
RUN dotnet restore CocktailQuest.Api/CocktailQuest.Api.csproj

COPY CocktailQuest.Api/ CocktailQuest.Api/
RUN dotnet publish CocktailQuest.Api/CocktailQuest.Api.csproj --no-restore --configuration Release --output /app

# ---------- Etapa 2: correr ----------
# Solo lo necesario para ejecutar la API: ni el SDK ni el código fuente.
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=compilar /app .

# Azure recibe el pedido por HTTPS y se lo pasa a la API por HTTP, avisando en una cabecera
# cómo llegó. Con esto la API lee esa cabecera y sabe que el pedido original era seguro.
ENV ASPNETCORE_FORWARDEDHEADERS_ENABLED=true

# Usuario sin permisos de administrador, que ya viene creado en la imagen de Microsoft.
USER $APP_UID

# El puerto de fábrica de las imágenes de .NET.
EXPOSE 8080

# Sin nada más, levanta la API. Con "migrar" al final, prepara la base y termina:
#   docker run ... cocktailquest-api migrar
ENTRYPOINT ["dotnet", "CocktailQuest.Api.dll"]
