// La API de CocktailQuest en Azure, descrita en un archivo.
// Bicep compara esto con lo que hay en Azure y crea o cambia solo lo que haga falta,
// así que se puede aplicar en cada deploy.

@description('Región de Azure. Por defecto, la del grupo de recursos.')
param location string = resourceGroup().location

@description('Imagen a publicar, con su etiqueta. Tiene que ser pública.')
param imagen string

@description('Identifica cada deploy. Al cambiar, Azure levanta una copia nueva y toma las claves actuales.')
param sufijoRevision string

@secure()
param connectionString string

@secure()
param jwtKey string

// El "entorno" es el lugar donde viven las aplicaciones. Solo no cuesta nada.
resource entorno 'Microsoft.App/managedEnvironments@2025-07-01' = {
  name: 'cocktailquest-entorno'
  location: location
  properties: {
    // No guardar los registros: Log Analytics cobra por GB. En vivo se ven igual desde el portal.
    appLogsConfiguration: {
      destination: 'none'
    }
    // Consumption: se paga por segundo de uso, y tiene una cuota gratis todos los meses.
    workloadProfiles: [
      {
        name: 'Consumption'
        workloadProfileType: 'Consumption'
      }
    ]
  }
}

resource api 'Microsoft.App/containerApps@2025-07-01' = {
  name: 'cocktailquest-api'
  location: location
  properties: {
    environmentId: entorno.id
    workloadProfileName: 'Consumption'
    configuration: {
      // Una sola versión activa: la nueva reemplaza a la anterior cuando ya está lista.
      activeRevisionsMode: 'Single'
      ingress: {
        external: true
        targetPort: 8080
        // Solo HTTPS: si alguien entra por HTTP, Azure lo redirige.
        allowInsecure: false
      }
      secrets: [
        {
          name: 'conexion-base'
          value: connectionString
        }
        {
          name: 'jwt-key'
          value: jwtKey
        }
      ]
    }
    template: {
      revisionSuffix: sufijoRevision
      containers: [
        {
          name: 'api'
          image: imagen
          // El tamaño más chico que ofrece Azure: la cuota gratis alcanza para unas 200 horas de uso por mes.
          resources: {
            cpu: json('0.25')
            memory: '0.5Gi'
          }
          env: [
            {
              name: 'ConnectionStrings__DefaultConnection'
              secretRef: 'conexion-base'
            }
            {
              name: 'Jwt__Key'
              secretRef: 'jwt-key'
            }
          ]
        }
      ]
      // EL TOPE DE COSTO. Mínimo 0: sin pedidos se apaga y no gasta. Máximo 1: por más pedidos
      // que lleguen, nunca hay más de una copia corriendo. Subir estos números puede costar plata.
      scale: {
        minReplicas: 0
        maxReplicas: 1
      }
    }
  }
}

output url string = 'https://${api.properties.configuration.ingress.fqdn}'
