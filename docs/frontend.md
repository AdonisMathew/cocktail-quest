# Frontend

## Decisión: Flutter para la app Android

**Fecha:** 12/12/2026

El cliente de CocktailQuest va a ser una app móvil hecha con **Flutter** (lenguaje Dart), pensada primero para Android y publicada en Google Play. La web queda fuera del MVP.

Se compararon tres opciones: .NET MAUI, React Native con Expo y Flutter.

### Por qué Flutter

- **La app es muy visual.** El estilo Duolingo pide animaciones, transiciones, barras de progreso y feedback al responder. Flutter dibuja cada pixel con su propio motor (Impeller), así que la UI se ve y se mueve igual en cualquier teléfono, y las animaciones son parte central del framework, no un agregado.
- **Una sola herramienta para todo.** Flutter trae su propio set de widgets (Material 3), su gestor de paquetes (`pub`) y `flutter doctor` para revisar la instalación. Menos piezas sueltas para configurar.
- **Ecosistema grande y estable.** Versión actual al momento de decidir: Flutter 3.44 con Dart 3.12 (mayo 2026). En la encuesta de Stack Overflow 2024 Flutter tenía 9,4 % de uso y React Native 8,4 %: están parejos, Flutter un poco arriba.
- **Suma al portfolio.** Mostrar una API en .NET más una app móvil nativa en otro stack muestra que sabés conectar un cliente real con tu backend, que es lo que importa.

### Qué se descartó y por qué

| Opción | Por qué no |
|---|---|
| **.NET MAUI** | Tenía la ventaja de seguir en C#, pero en 2026 acumuló varios problemas reportados en Android con .NET 10, tiene menos librerías y menos ejemplos de UI animada. Para una app con mucho movimiento era la apuesta más arriesgada. |
| **React Native con Expo** | Era la recomendación inicial: JavaScript/TypeScript sirve también para trabajos web y Expo simplifica mucho el build (SDK 58, octubre 2026). Se eligió Flutter por preferencia personal y por el foco en una UI muy animada. |

### Lo que cuesta esta decisión

- **Dart desde cero.** Es un lenguaje nuevo, aunque se parece bastante a C# (tipado, clases, `async`/`await`, null safety). La curva es corta viniendo de .NET.
- **Menos transferencia a trabajos web.** Lo que se aprende de Flutter sirve sobre todo para mobile. Es un costo aceptado.
- **Play Store exige `targetSdk` 36** desde el 31/8/2026. Antes de publicar hay que revisar que el proyecto lo cumpla (está en `android/app/build.gradle.kts`, normalmente toma el valor de `flutter.targetSdkVersion`).

---

## Prueba mínima: login contra la API

Objetivo: comprobar que Flutter puede hablar con nuestra API antes de arrancar el Sprint 6. Una sola pantalla con email y contraseña que llama a `POST /api/auth/login` y muestra el usuario.

No es todavía el frontend definitivo: es un "hola mundo" conectado. La estructura de carpetas, el manejo del token y el diseño se definen en el Sprint 6.

### 0. Lo que tiene que estar andando antes

- PostgreSQL corriendo y el `appsettings.Development.json` creado (ver [`setup-local.md`](./setup-local.md)).
- Un usuario registrado. Lo más rápido es por Swagger con `POST /api/auth/registro`.

### 1. Instalar Flutter en Windows

1. Seguí la guía oficial de instalación para Windows y Android: <https://docs.flutter.dev/get-started/install>.
2. Instalá Android Studio: trae el Android SDK y el emulador.
3. Aceptá las licencias de Android y revisá que todo esté en verde:

```bash
flutter doctor --android-licenses
flutter doctor
```

`flutter doctor` te dice qué falta, punto por punto. Hasta que la línea de Android no quede con ✓, no sigas.

### 2. Crear un emulador

En Android Studio: **Device Manager → Create device**, elegí un Pixel con una imagen de sistema reciente y arrancalo. Con el emulador abierto, `flutter devices` lo tiene que listar.

### 3. Crear el proyecto dentro de `frontend/`

```bash
cd frontend
flutter create --project-name cocktail_quest --org io.github.adonismathew .
flutter pub add http
```

- El `.` crea el proyecto en la carpeta actual en vez de en una subcarpeta.
- `--org` define el **applicationId** (`io.github.adonismathew.cocktail_quest`). Es el identificador de la app en Google Play y **no se puede cambiar después de publicar**, así que vale la pena elegirlo ahora con calma.
- `http` es el paquete oficial de Dart para hacer requests, el equivalente a `HttpClient` en .NET.

### 4. Permitir HTTP (sin S) solo en debug

Android bloquea por defecto las conexiones `http://` sin cifrar. En desarrollo la API corre en HTTP, así que se habilita **solo para el build de debug**, en `android/app/src/debug/AndroidManifest.xml`:

```xml
<manifest xmlns:android="http://schemas.android.com/apk/res/android">
    <uses-permission android:name="android.permission.INTERNET"/>
    <application android:usesCleartextTraffic="true"/>
</manifest>
```

El manifest de `debug` se combina con el principal solo cuando compilás en debug. El de release no se toca: en producción la API va a estar en HTTPS.

### 5. El código: `lib/main.dart`

Reemplazá todo el contenido de `lib/main.dart` por esto:

```dart
import 'dart:convert';

import 'package:flutter/material.dart';
import 'package:http/http.dart' as http;

// 10.0.2.2 es la "localhost" de tu PC vista desde el emulador de Android.
// Desde el emulador, "localhost" es el propio emulador, no tu PC.
const apiBaseUrl = 'http://10.0.2.2:5263';

void main() => runApp(const CocktailQuestApp());

class CocktailQuestApp extends StatelessWidget {
  const CocktailQuestApp({super.key});

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      title: 'CocktailQuest',
      theme: ThemeData(colorSchemeSeed: Colors.teal),
      home: const LoginPage(),
    );
  }
}

class LoginPage extends StatefulWidget {
  const LoginPage({super.key});

  @override
  State<LoginPage> createState() => _LoginPageState();
}

class _LoginPageState extends State<LoginPage> {
  final _emailController = TextEditingController();
  final _passwordController = TextEditingController();
  bool _cargando = false;
  String? _mensaje;

  @override
  void dispose() {
    // Igual que un IDisposable: los controllers se liberan cuando la pantalla se destruye.
    _emailController.dispose();
    _passwordController.dispose();
    super.dispose();
  }

  void _mostrar(String mensaje) {
    if (!mounted) return; // la pantalla pudo cerrarse mientras esperábamos la API
    setState(() => _mensaje = mensaje);
  }

  Future<void> _login() async {
    setState(() {
      _cargando = true;
      _mensaje = null;
    });

    try {
      final respuesta = await http
          .post(
            Uri.parse('$apiBaseUrl/api/auth/login'),
            headers: {'Content-Type': 'application/json'},
            body: jsonEncode({
              'email': _emailController.text.trim(),
              'password': _passwordController.text,
            }),
          )
          .timeout(const Duration(seconds: 10));

      // utf8.decode para que los acentos lleguen bien ("Email o contraseña incorrectos.").
      final datos = jsonDecode(utf8.decode(respuesta.bodyBytes)) as Map<String, dynamic>;

      if (respuesta.statusCode == 200) {
        final usuario = datos['usuario'] as Map<String, dynamic>;
        _mostrar('¡Hola, ${usuario['nombreUsuario']}! '
            'Nivel ${usuario['nivel']}, ${usuario['xp']} XP.\n'
            'Token válido hasta ${datos['expiraEn']}.');
      } else {
        // 400 y 401 vuelven como ProblemDetails: el mensaje está en "title".
        _mostrar('Error ${respuesta.statusCode}: ${datos['title']}');
      }
    } catch (e) {
      _mostrar('No pude conectar con la API: $e');
    } finally {
      if (mounted) setState(() => _cargando = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('CocktailQuest')),
      body: Padding(
        padding: const EdgeInsets.all(24),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            TextField(
              controller: _emailController,
              decoration: const InputDecoration(labelText: 'Email'),
              keyboardType: TextInputType.emailAddress,
            ),
            const SizedBox(height: 12),
            TextField(
              controller: _passwordController,
              decoration: const InputDecoration(labelText: 'Contraseña'),
              obscureText: true,
            ),
            const SizedBox(height: 24),
            FilledButton(
              onPressed: _cargando ? null : _login, // null = botón deshabilitado
              child: _cargando
                  ? const SizedBox(
                      height: 20,
                      width: 20,
                      child: CircularProgressIndicator(strokeWidth: 2),
                    )
                  : const Text('Entrar'),
            ),
            if (_mensaje != null) ...[
              const SizedBox(height: 24),
              Text(_mensaje!),
            ],
          ],
        ),
      ),
    );
  }
}
```

Conceptos que aparecen, comparados con C#:

| Flutter / Dart | Parecido en .NET |
|---|---|
| `Widget` | Un componente de UI. En Flutter **todo** es un widget: texto, padding, columnas, la app entera. |
| `StatelessWidget` / `StatefulWidget` | Componente sin estado / con estado. El estado vive en la clase `State`. |
| `setState(() { ... })` | Avisa que cambió el estado y que hay que redibujar. Sin `setState`, la pantalla no se entera. |
| `Future<void>` + `async`/`await` | `Task` + `async`/`await`. Funciona igual. |
| `Map<String, dynamic>` | Un `Dictionary<string, object>`. Más adelante se reemplaza por clases tipadas, como los DTOs. |
| `String?` | Tipo nullable, igual que en C# con nullable habilitado. |

### 6. Correr las dos cosas

En una terminal, la API con el perfil **http** (sin HTTPS, para que no intente redirigir):

```bash
cd backend/CocktailQuest.Api
dotnet run --launch-profile http
```

En otra terminal, con el emulador abierto:

```bash
cd frontend
flutter run
```

### 7. Qué tiene que pasar

| Prueba | Resultado esperado |
|---|---|
| Email y contraseña correctos | "¡Hola, {usuario}! Nivel 1, 0 XP." y la fecha de vencimiento del token. |
| Contraseña incorrecta | "Error 401: Email o contraseña incorrectos." |
| Email con formato inválido | "Error 400: One or more validation errors occurred." (el detalle de cada campo viene en `errors`). |
| API apagada | "No pude conectar con la API: ..." |

Si llegás a los cuatro, la prueba está aprobada.

### Problemas comunes

- **`Connection refused`**: la API no está corriendo, o estás usando `localhost` en vez de `10.0.2.2`.
- **`Cleartext HTTP traffic not permitted`**: falta el paso 4, o lo pusiste en el manifest de `main` en vez del de `debug`.
- **Timeout desde un teléfono físico**: `10.0.2.2` solo funciona en el emulador. En un teléfono real hay que usar la IP de tu PC en la red local y hacer que la API escuche en esa IP. Para esta prueba, quedate con el emulador.

---

## Pendiente para el Sprint 6

- Estructura de carpetas del proyecto Flutter (pantallas, servicios, modelos).
- Dónde guardar el token de forma segura y qué hacer cuando vence.
- Manejo de estado (qué librería usar, si hace falta alguna).
- Tests de widgets.
- CI para el frontend.
