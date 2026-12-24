# Deploy: publicar la API en internet

Hoy la API corre en tu PC, y si la apagás la app no anda. Esta guía la pone en internet, sin costo mensual mientras el uso entre en los planes gratis.

> **Mergear a `main` no publica nada** hasta que vos hagas el [paso 6](#paso-6-prender-el-deploy). Hasta ahí podés parar cuando quieras.

## Cómo queda armado

Pensalo como un bar:

| Pieza | Qué es | En el bar |
|---|---|---|
| **Docker** | Una caja (*imagen*) con la API y todo lo que necesita para correr en cualquier computadora | La barra móvil, ya equipada |
| **GHCR** | El depósito de GitHub donde se guardan esas cajas | El depósito |
| **Neon** | PostgreSQL en internet: guarda usuarios, lecciones y progreso | La bodega |
| **Azure Container Apps** | La computadora de Microsoft donde corre la caja | El local |
| **GitHub Actions** | El programa que hace todo lo anterior en cada merge | Quien arma y lleva la barra |

Cuando el deploy está prendido, cada merge a `main` que toca el backend hace esto, en orden, y si algo falla se detiene ahí:

1. Corre todas las pruebas.
2. Arma la imagen y la guarda en GHCR.
3. Actualiza las tablas de Neon.
4. Publica la versión nueva en Azure. La anterior sigue atendiendo hasta que la nueva está lista.
5. Prueba que la API publicada responda y llegue a la base.

## Cuánto cuesta

Precios y límites leídos en las páginas oficiales el 24/12/2026 ([fuentes](#fuentes)). Conviene volver a mirarlos antes de publicar.

| Servicio | Gratis | Si te pasás |
|---|---|---|
| **Neon** (plan Free) | 1 GB de datos, 100 horas de cómputo y 5 GB de tráfico por mes. Sin tarjeta | Se pausa hasta el mes siguiente. **No cobra** |
| **GitHub** (Actions y GHCR) | Gratis para repositorios e imágenes públicas | No cobra |
| **Azure Container Apps** | Por mes: 180.000 vCPU-segundos, 360.000 GiB-segundos y 2 millones de pedidos | **Cobra lo que exceda**, si pasaste la cuenta a pago por uso |

Con el tamaño que usamos (0,25 vCPU y 0,5 GiB), lo gratis de Azure alcanza para unas **200 horas por mes con la API despierta**. Sin pedidos se duerme a los 5 minutos y deja de contar.

### Dónde puede cobrar Azure

- **Más de 200 horas despierta:** cerca de USD 0,027 por hora extra. Si no durmiera en todo el mes, serían **unos USD 15**. No puede ser más por este lado, porque `infra/api.bicep` permite una sola copia.
- **Más de 2 millones de pedidos por mes:** USD 0,40 por cada millón extra. **Esto no tiene tope:** si alguien bombardea la API a propósito, sigue sumando. El [límite de intentos](./api.md#límite-de-intentos) no lo evita, porque un pedido frenado también llegó a la API y Azure lo cuenta.
- **Más de 100 GB de tráfico de salida por mes:** se cobra por GB.
- **Cualquier otra cosa que crees en Azure**, fuera de esta guía.

La alerta del paso 3 **avisa por mail, pero no frena el gasto**, y puede tardar más de un día en enterarse. Si llega, [apagá todo](#cómo-apagar-todo) y después mirá qué pasó.

### Qué perdés por no pagar

La primera respuesta después de un rato sin uso tarda más, porque la API y la base tienen que despertarse. Para mostrarla en entrevistas y con pocos usuarios, alcanza.

---

## Paso 1. Crear la base en Neon

Neon es el mismo PostgreSQL que usás en tu PC, pero en internet.

1. Creá la cuenta en [neon.com](https://neon.com), con el plan **Free**.
2. Creá un proyecto:
   - **Región:** AWS South America (São Paulo). Queda cerca de Tucumán, y en la misma ciudad que Azure Brazil South. Eso importa porque la API le habla a la base varias veces por pedido.
   - **PostgreSQL:** 18, el que viene marcado y el mismo que prueba la CI.
   - **Nombre de la base:** `cocktailquest`.
3. En la configuración del cómputo (*compute*), bajá el **máximo a 0,25 CU**. Así las 100 horas gratis rinden 400 horas reales, más que las 200 de Azure.
4. Tocá **Connect**, apagá **Connection pooling** y anotá el host, el usuario y la contraseña. El *pooling* reparte pocas conexiones entre muchos clientes; con una sola copia de la API no hace falta, y para cambiar tablas Neon recomienda la conexión directa.
5. Con esos datos armá el *connection string*, todo en una línea:

```text
Host=EL_HOST;Database=cocktailquest;Username=EL_USUARIO;Password=LA_CONTRASEÑA;SSL Mode=VerifyFull;Channel Binding=Require;GSS Encryption Mode=Disable;Maximum Pool Size=10;Connection Idle Lifetime=60
```

| Parte | Para qué |
|---|---|
| `SSL Mode=VerifyFull` | Cifra la conexión y comprueba que del otro lado esté Neon de verdad |
| `Channel Binding=Require` | Impide que alguien en el medio reutilice tu login |
| `GSS Encryption Mode=Disable` | No intenta otro tipo de cifrado (Kerberos) que Neon no usa. Sin esto, el registro muestra un error que asusta y no importa |
| `Maximum Pool Size=10` | Con una API tan chica, más conexiones no la hacen más rápida |
| `Connection Idle Lifetime=60` | Suelta las conexiones sin uso al minuto, antes de que Neon se duerma (5 minutos) y las corte |

> 🔑 Ese texto tiene la contraseña de tu base. Va en un solo lugar, el paso 4. Nunca en el repo, en un chat ni en una captura.

## Paso 2. Crear la cuenta de Azure

Hay dos caminos. **Si cumplís los requisitos, el de estudiantes es el más seguro**, porque no tiene tarjeta de la cual cobrar.

| | Azure for Students | Cuenta gratuita común |
|---|---|---|
| **Tarjeta** | No pide | Pide, para verificar tu identidad |
| **Crédito** | USD 100 por 12 meses, renovable mientras seas estudiante | USD 200 por 30 días |
| **Cuando se termina** | La cuenta se desactiva | Se desactiva, salvo que la pases a **pago por uso** |
| **Requisitos** | Ser estudiante universitario de tiempo completo, mayor de 18 y verificarlo con el mail de la facultad | Ninguno especial |

En la cuenta común, después de los 30 días hay que pasarla a pago por uso para que la API siga publicada. Ahí los límites gratis de Container Apps siguen valiendo todos los meses, pero lo que exceda se cobra a tu tarjeta.

Si terminaste la cursada, fijate si todavía cumplís lo de "tiempo completo": eso lo declarás vos al registrarte.

## Paso 3. Preparar Azure

### 3.1 La alerta de gasto, primero

1. En el [portal de Azure](https://portal.azure.com), entrá a **Subscriptions** → tu suscripción → **Budgets** → **Add**.
2. Nombre `cocktailquest`, período **mensual**, monto **1** dólar.
3. En las alertas, poné dos: tipo **Actual** al 50 % y tipo **Forecasted** (lo que Azure calcula que vas a gastar) al 100 %. Cargá tu mail.

En una suscripción nueva, esta pantalla puede tardar hasta 48 horas en habilitarse. Podés seguir con los pasos 3.2 a 5, pero **no hagas el paso 6 sin la alerta**.

### 3.2 Los permisos para GitHub

GitHub Actions necesita permiso para publicar en tu Azure. En vez de guardar una contraseña, usamos **OIDC**: en cada deploy, GitHub muestra un pase firmado que vence en minutos, y Azure lo acepta solo si viene de este repo y de este entorno. No hay ninguna clave que se pueda filtrar.

1. En el portal, abrí **Cloud Shell** (el ícono `>_` de arriba). Es una terminal que ya entró con tu cuenta.
2. Elegí **Bash** y **No storage account required**. La otra opción crea un almacenamiento que puede costar centavos.
3. Pegá este bloque entero:

```bash
# Habilitar en tu cuenta los dos servicios que usamos. Tarda un par de minutos.
az provider register --namespace Microsoft.App --wait
az provider register --namespace Microsoft.ManagedIdentity --wait

# El grupo: una carpeta que contiene todo lo de CocktailQuest. Borrarla borra todo.
az group create --name cocktailquest --location brazilsouth --output none

# La identidad: el "usuario" con el que entra GitHub. No tiene contraseña.
az identity create --name cocktailquest-deploy --resource-group cocktailquest --output none

# El pase: acepta solo a este repo, y solo desde el entorno "produccion".
az identity federated-credential create \
  --name github \
  --identity-name cocktailquest-deploy \
  --resource-group cocktailquest \
  --issuer https://token.actions.githubusercontent.com \
  --subject "repo:AdonisMathew@212447089/cocktail-quest@1357710732:environment:produccion" \
  --audiences api://AzureADTokenExchange \
  --output none

# El permiso: puede crear y cambiar cosas, pero solo adentro de ese grupo.
az role assignment create \
  --role Contributor \
  --assignee-object-id "$(az identity show -n cocktailquest-deploy -g cocktailquest --query principalId -o tsv)" \
  --assignee-principal-type ServicePrincipal \
  --scope "$(az group show -n cocktailquest --query id -o tsv)" \
  --output none

# Los tres datos para el paso 4. No son secretos: sin el pase de GitHub no sirven.
echo "AZURE_CLIENT_ID       $(az identity show -n cocktailquest-deploy -g cocktailquest --query clientId -o tsv)"
echo "AZURE_TENANT_ID       $(az account show --query tenantId -o tsv)"
echo "AZURE_SUBSCRIPTION_ID $(az account show --query id -o tsv)"
```

Nada de esto cuesta plata ni publica nada: son permisos y una carpeta vacía.

Los números después de cada `@` son los identificadores de tu usuario y del repo en GitHub. GitHub los usa en los repos creados desde el 15/7/2026 para que nadie pueda hacerse pasar por vos si algún día cambia un nombre. **Si renombrás el repo, hay que crear el pase de nuevo** con el nombre nuevo.

4. En la misma terminal, generá la clave con la que se firman los tokens de login, y copiala:

```bash
openssl rand -base64 48
```

Tiene que ser distinta de la de tu PC. Si algún día la cambiás, todos los usuarios tienen que volver a hacer login.

## Paso 4. Cargar los datos en GitHub

En el repo, entrá a **Settings**.

1. **Environments** → **New environment** → `produccion` (sin tilde, tal cual).
   - En **Deployment branches and tags**, elegí **Selected branches and tags** y agregá `main`. Así una rama cualquiera no puede leer las claves.
   - En **Environment secrets**, agregá estos dos. Un *secret* no se puede volver a leer: ni vos lo ves después.

| Secret | Valor |
|---|---|
| `NEON_CONNECTION_STRING` | El texto del paso 1 |
| `JWT_KEY` | La clave del paso 3 |

2. **Secrets and variables** → **Actions** → pestaña **Variables** → **New repository variable**. Agregá las tres del paso 3:

| Variable |
|---|
| `AZURE_CLIENT_ID` |
| `AZURE_TENANT_ID` |
| `AZURE_SUBSCRIPTION_ID` |

Todavía **no** crees `DEPLOY_ACTIVO`.

## Paso 5. Armar la primera imagen y hacerla pública

1. En el repo: **Actions** → **Deploy** → **Run workflow**. Como el deploy está apagado, corre las pruebas, arma la imagen y para ahí.
2. En tu perfil de GitHub: **Packages** → `cocktailquest-api` → **Package settings** → **Change visibility** → **Public**.

La imagen tiene que ser pública para que Azure la descargue sin usuario ni contraseña. No expone nada nuevo: es este mismo código, que ya es público, y las claves no están adentro.

> GitHub avisa que **un paquete público no puede volver a ser privado**. Se puede borrar.

## Paso 6. Prender el deploy

**Este paso publica la API en internet.** Antes, revisá que la alerta de gasto exista.

1. **Settings** → **Secrets and variables** → **Actions** → **Variables** → creá `DEPLOY_ACTIVO` con el valor `true`. Tiene que ser una variable **del repositorio**, no del entorno.
2. **Actions** → **Deploy** → **Run workflow**.
3. Cuando termine en verde, la dirección de la API aparece en el resumen de esa corrida.

Abrí esa dirección con `/health` al final: tiene que decir `Healthy`. La dirección sola da 404, y está bien, porque la API no tiene página de inicio. Swagger tampoco está: es solo para desarrollo.

Desde ahora, cada merge a `main` que toque el backend se publica solo.

---

## Cómo apagar todo

- **Frenar los deploys nuevos:** cambiá `DEPLOY_ACTIVO` a `false`. Lo que está publicado sigue andando.
- **Apagar la API ya:** en el portal, `cocktailquest-api` → **Stop**. Con **Start** vuelve.
- **Borrar todo lo de Azure:** en Cloud Shell, `az group delete --name cocktailquest`. Los datos quedan a salvo, porque están en Neon. Para volver a publicar hay que repetir el paso 3.2.

## Si algo falla

| Qué ves | Qué es |
|---|---|
| `Falta configurar: ...` | Falta esa variable o ese secret (paso 4) |
| `La imagen no es pública todavía` | Falta el punto 2 del paso 5 |
| Cloud Shell no abre y nombra `Microsoft.CloudShell` | Falta habilitarlo: **Subscriptions** → tu suscripción → **Resource providers** → `Microsoft.CloudShell` → **Register** |
| `AADSTS70021` o `No matching federated identity record found` | El pase no coincide. El mensaje muestra el *subject* que mandó GitHub: tiene que ser idéntico al del paso 3.2 |
| `AuthorizationFailed` | El permiso tarda unos minutos en activarse. Esperá y volvé a correrlo |
| `relation "__EFMigrationsHistory" does not exist` o `Failed executing DbCommand` en el primer deploy | Es normal: EF busca la lista de migraciones, no la encuentra porque la base está vacía, y la crea |
| Falla "Actualizar la base en Neon" | Revisá el connection string. Azure no se tocó: sigue la versión anterior |
| `La versión nueva no arrancó` | Mirá **Log stream** en el portal. La versión anterior sigue atendiendo |
| La cuenta no permite crear en `brazilsouth` | Pasa en algunas cuentas de estudiante. Creá el grupo en otra región permitida; la API va a estar más lejos de la base |

**Volver atrás:** revertí el Pull Request en GitHub, y ese merge publica el código anterior. Las migraciones **no** se deshacen solas: por eso conviene que cada una agregue cosas y no borre columnas que la versión anterior todavía usa.

## Decisiones del deploy

- **La API no toca las tablas al arrancar en producción.** Lo hace el deploy, una sola vez, con el comando `migrar` de la misma imagen. Si las cambiara cada copia al arrancar, un error dejaría la API caída, y cada despertar sería más lento.
- **Mínimo 0 copias, máximo 1.** Es el tope de costo, y está en `infra/api.bicep` para que cada deploy lo vuelva a aplicar aunque alguien lo cambie a mano. El día que una copia no alcance, es porque hay usuarios.
- **El registro y el login tienen un límite de intentos por IP** ([detalle](./api.md#límite-de-intentos)). La API toma la IP del último valor de `X-Forwarded-For`, el único que escribe Azure; los anteriores los puede inventar quien hace el pedido. Los intentos se cuentan en la memoria de la API, para no gastar base ni sumar otro servicio. Por eso:
  - se olvidan cuando la API se duerme o se publica una versión nueva;
  - si algún día hay más de una copia, cada una cuenta por su lado.
- **`GET /health` no consulta la base.** Si lo hiciera, cada chequeo despertaría a Neon y gastaría horas gratis.
- **La infraestructura se escribe en Bicep** y no se arma con clics: queda versionada, se revisa en un Pull Request y se puede recrear.
- **Azure no guarda los registros** (*logs*). El servicio que los guarda cobra por GB. En vivo se ven en **Log stream**; los viejos se pierden.
- **La imagen se etiqueta con el commit** y no con `latest`: siempre se sabe qué código está publicado.
- **La CI usa un PostgreSQL de verdad.** Arma la misma imagen, corre las migraciones y prueba la API por HTTP antes de publicar.

## Pendiente

- **Un ataque desde muchas direcciones a la vez.** El límite es por IP, así que quien controle muchas puede probar más. Tampoco hay verificación de email, así que se pueden crear cuentas con mails inventados.
- **Actualizar el contenido con usuarios reales.** El contenido se carga una sola vez, con la base vacía. Antes del primer cambio a `contenido.json` o `cocteles.json` después de publicar, hay que resolver el [issue #39](https://github.com/AdonisMathew/cocktail-quest/issues/39).

## Fuentes

- [Precios de Azure Container Apps](https://azure.microsoft.com/en-us/pricing/details/container-apps/) y [cómo se factura](https://learn.microsoft.com/en-us/azure/container-apps/billing)
- [Cabeceras que agrega Azure](https://learn.microsoft.com/en-us/azure/container-apps/ingress-overview), entre ellas `X-Forwarded-For`
- [Tráfico de salida de Azure](https://azure.microsoft.com/en-us/pricing/details/bandwidth/)
- [Cuenta gratuita de Azure](https://learn.microsoft.com/en-us/azure/cost-management-billing/manage/avoid-charges-free-account) y [Azure for Students](https://azure.microsoft.com/students)
- [Presupuestos y alertas de Azure](https://learn.microsoft.com/azure/cost-management-billing/costs/tutorial-acm-create-budgets)
- [Precios de Neon](https://neon.com/pricing) y [regiones](https://neon.com/docs/introduction/regions). La página de regiones dice que los proyectos gratis sin uso por 90 días se pueden borrar, y la de precios dice que no. Por las dudas, usá la API al menos una vez cada tanto.
- [Costo de GitHub Packages](https://docs.github.com/en/billing/concepts/product-billing/github-packages)
- [Pases de GitHub para Azure](https://learn.microsoft.com/en-us/entra/workload-id/workload-identities-github-immutable-subjects)
