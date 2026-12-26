# EvernoteClone

Aplicación de escritorio para toma de notas con texto enriquecido, construida con WPF y .NET 10. Permite organizar notas en cuadernos, aplicar formato de texto, y dictar notas por voz. Utiliza Firebase como backend y Azure Blob Storage para almacenar el contenido.

## Tecnologías

- **.NET 10** / **WPF** (Windows Presentation Foundation)
- **Firebase Realtime Database** — almacenamiento de metadatos (notas y cuadernos)
- **Firebase Authentication** — registro e inicio de sesión por email/password
- **Azure Blob Storage** — almacenamiento de archivos RTF con el contenido de las notas
- **Azure Cognitive Services Speech** — reconocimiento de voz (speech-to-text)

## Arquitectura

El proyecto sigue el patrón **MVVM** (Model-View-ViewModel):

```
EvernoteClone/
├── App.xaml.cs             # Arranque: configuración, login y ventana principal
├── Configuration/          # Opciones de Firebase y Azure
├── Models/                 # Modelos de datos (User, Notebook, Note)
│   ├── Base/               # Clase base con notificación de cambios
│   └── Interfaces/         # Contratos de los modelos
├── Services/
│   ├── Interfaces/         # Contratos que usan los ViewModel
│   ├── Exceptions/         # Error común de los servicios
│   ├── Firebase/           # Autenticación y base de datos
│   └── Azure/              # Contenido de las notas y dictado
├── Views/                  # Vistas XAML
│   ├── LoginWindow.xaml    # Ventana de login/registro
│   ├── NotesWindow.xaml    # Ventana principal
│   └── UserControls/       # Controles reutilizables
└── ViewModels/             # Lógica de presentación
    ├── LoginVM.cs
    ├── NotebookVM.cs
    ├── NotesVM.cs
    └── Commands/           # Implementaciones de ICommand

EvernoteClone.Tests/        # Pruebas de los ViewModel y los servicios de Firebase
database.rules.json         # Reglas de seguridad de Realtime Database
```

Los ViewModel dependen de las interfaces de `Services/Interfaces/`, no de WPF ni de Firebase o Azure.

## Funcionalidades

- **Autenticación** — Registro e inicio de sesión con Firebase Auth
- **Cuadernos** — Crear, renombrar y organizar cuadernos por usuario
- **Notas** — Crear y editar notas dentro de cada cuaderno
- **Editor de texto enriquecido** — Negrita, cursiva, subrayado, familia y tamaño de fuente
- **Dictado por voz** — Transcripción de voz a texto con Azure Speech Services
- **Almacenamiento en la nube** — Las notas se guardan como archivos RTF en Azure Blob Storage

## Requisitos previos

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- Windows para ejecutar la aplicación WPF.
- Visual Studio 2026 o JetBrains Rider con soporte para .NET 10.
- Cuenta de Firebase con Realtime Database y Authentication habilitados
- Cuenta de Azure con Storage Account y Cognitive Services (Speech)

## Configuración

Las claves no se escriben en el código. Guárdalas con `user-secrets`, que las deja fuera del repositorio:

```bash
dotnet user-secrets set "Firebase:ApiKey" "TU_FIREBASE_API_KEY" --project EvernoteClone
dotnet user-secrets set "Firebase:DatabaseUrl" "https://TU_PROYECTO.firebaseio.com" --project EvernoteClone
dotnet user-secrets set "AzureStorage:ConnectionString" "TU_CONNECTION_STRING" --project EvernoteClone
dotnet user-secrets set "AzureSpeech:Key" "TU_SPEECH_API_KEY" --project EvernoteClone
```

| Clave | Obligatoria | Valor por defecto |
|---|---|---|
| `Firebase:ApiKey` | Sí | |
| `Firebase:DatabaseUrl` | Sí, con `https` | |
| `AzureStorage:ConnectionString` | Para guardar y abrir el contenido de las notas | |
| `AzureStorage:ContainerName` | No | `notes` |
| `AzureSpeech:Key` | Para el dictado | |
| `AzureSpeech:Region` | No | `southcentralus` |

También se pueden usar variables de entorno con el prefijo `EVERNOTECLONE_` y doble guion bajo, por ejemplo `EVERNOTECLONE_Firebase__ApiKey`. Tienen prioridad sobre `user-secrets`.

### Reglas de Firebase

Publica el contenido de `database.rules.json` en Realtime Database > Reglas. Limitan a cada usuario a sus propios cuadernos y notas, y crean el índice por `UserId` que necesitan las consultas.

Las notas creadas con versiones anteriores no tienen `UserId` y no aparecerán hasta que se les añada con el identificador de su propietario.

### Límites de seguridad

La cadena de conexión de Azure da acceso a todo el almacenamiento, así que la aplicación está pensada para uso personal. Para distribuirla a otras personas haría falta un servidor que entregue permisos temporales por nota.

## Ejecución

```bash
dotnet restore
dotnet run --project EvernoteClone
```

La aplicación solo se ejecuta en Windows, pero se puede compilar y probar también en macOS y Linux:

```bash
dotnet build
dotnet test
```

## Paquetes NuGet

| Paquete | Versión | Proyecto |
|---------|---------|----------|
| Azure.Storage.Blobs | 12.30.2 | EvernoteClone |
| Microsoft.CognitiveServices.Speech | 1.53.2 | EvernoteClone |
| Microsoft.Extensions.Configuration.Binder | 11.0.1 | EvernoteClone |
| Microsoft.Extensions.Configuration.EnvironmentVariables | 11.0.1 | EvernoteClone |
| Microsoft.Extensions.Configuration.UserSecrets | 11.0.1 | EvernoteClone |
| Microsoft.Xaml.Behaviors.Wpf | 1.1.161 | EvernoteClone |
| Newtonsoft.Json | 13.0.4 | Ambos |
| Microsoft.NET.Test.Sdk | 18.13.0 | EvernoteClone.Tests |
| Moq | 4.21.0 | EvernoteClone.Tests |
| xunit.runner.visualstudio | 4.0.2 | EvernoteClone.Tests |
| xunit.v3.mtp-off | 4.0.4 | EvernoteClone.Tests |
