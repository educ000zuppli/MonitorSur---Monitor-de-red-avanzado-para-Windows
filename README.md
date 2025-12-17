# 🔍 MonitorSur - Monitor de Red Avanzado para Windows

![Version](https://img.shields.io/badge/version-1.0-blue.svg)
![Platform](https://img.shields.io/badge/platform-Windows-lightgrey.svg)
![License](https://img.shields.io/badge/license-MIT-green.svg)

MonitorSur es una herramienta profesional de monitoreo de red para Windows que te permite visualizar en tiempo real todos los procesos activos, sus conexiones de red, y gestionar el firewall de forma intuitiva. Diseñado con una interfaz moderna y oscura, proporciona información detallada sobre la actividad de red de tu sistema.
En solo 72kb

## ✨ Características Principales

### 📊 Monitoreo en Tiempo Real
- **Visualización de Procesos Activos**: Lista completa de procesos con información detallada (PID, memoria, threads, handles)
- **Conexiones de Red TCP/UDP**: Visualización de todas las conexiones activas con detalles de puertos y direcciones
- **Vista de Conexiones por Proceso**: Doble clic en cualquier proceso para ver todas sus conexiones de red
- **Auto-actualización Configurable**: Actualización automática cada 3 segundos (opcional)
- **Ordenamiento Dinámico**: Ordena por cualquier columna con un solo clic

### 🌍 Geolocalización de IPs
- **Identificación de País**: Geolocalización automática de direcciones IP remotas
- **Cache Inteligente**: Sistema de cache para optimizar consultas repetidas
- **Filtrado por País**: Filtra conexiones por país de origen

### 🔔 Sistema de Notificaciones
- **Detección de Programas Nuevos**: Notifica cuando un nuevo programa establece conexiones de red
- **Monitoreo Inteligente**: Detecta conexiones durante los primeros 10 segundos de ejecución
- **Historial de Notificaciones**: Almacena las últimas 5 notificaciones con detalles completos
- **Menú Contextual**: Click derecho para copiar IPs desde el historial
- **Ejecución en Segundo Plano**: Minimiza a la bandeja del sistema y continúa monitoreando

### 🔥 Gestión de Firewall
- **Visualización de Reglas**: Lista todas las reglas de firewall creadas por MonitorSur
- **Bloqueo de IPs**: Bloquea direcciones IP específicas (entrada y salida) con un solo clic
- **Historial de IPs Bloqueadas**: Mantiene un registro de todas las IPs bloqueadas manualmente
- **Desbloqueo Rápido**: Desbloquea IPs desde el historial con confirmación
- **Eliminación de Reglas**: Elimina reglas de firewall desde la interfaz

### 🔍 Sistema de Filtros Avanzado
- **Búsqueda en Tiempo Real**: Busca por nombre de proceso, IP, puerto o PID
- **Filtro por Estado**: Filtra conexiones establecidas, en escucha, o todas
- **Filtro por Conexiones**: Muestra solo procesos con conexiones activas
- **Filtro por País**: Filtra conexiones por país de origen
- **Combinación de Filtros**: Aplica múltiples filtros simultáneamente

### 🎨 Interfaz Moderna
- **Diseño Oscuro**: Interfaz moderna con tema oscuro para reducir fatiga visual
- **Navegación por Pestañas**: Organización clara en pestañas (Monitor, Firewall, Historial, Bloquear IP)
- **Colores Intuitivos**: Código de colores para estados de conexión (establecida, escuchando, etc.)
- **Responsive**: Interfaz adaptable y fácil de usar

### ⚙️ Configuración y Personalización
- **Inicio con Windows**: Opción para iniciar automáticamente con el sistema
- **Mensaje de Bienvenida**: Notificación personalizada al iniciar con Windows
- **Ignorar Navegadores**: Ignora automáticamente notificaciones de navegadores web comunes
- **Configuración de Notificaciones**: Activa/desactiva notificaciones de programas nuevos

## 📋 Requisitos del Sistema

- **Sistema Operativo**: Windows 7 o superior
- **.NET Framework**: 4.7.2 o superior
- **Permisos**: Se recomienda ejecutar como Administrador para funciones de firewall
- **Conexión a Internet**: Requerida para geolocalización de IPs

## 🚀 Instalación

1. Descarga la última versión desde [Releases](https://github.com/tu-usuario/MonitorSur/releases)
2. Extrae el archivo ZIP
3. Ejecuta `MonitorSur.exe`
4. (Opcional) Ejecuta como Administrador para habilitar funciones de firewall

## 📖 Uso

### Monitoreo Básico
1. Al iniciar, verás la lista de procesos activos ordenados por uso de memoria
2. Haz doble clic en cualquier proceso para ver sus conexiones de red
3. Usa el botón "🌐 Ver Conexiones de Red" para ver todas las conexiones activas

### Bloqueo de IPs
1. Ve a la pestaña "🚫 Bloquear IP"
2. Ingresa la dirección IP que deseas bloquear
3. Haz clic en "Bloquear IP (Entrada y Salida)"
4. Confirma la acción (requiere permisos de administrador)

### Gestión de Firewall
1. Ve a la pestaña "🔥 Firewall"
2. Visualiza todas las reglas creadas por MonitorSur
3. Selecciona una regla y haz clic en "Eliminar Regla Seleccionada" para eliminarla

### Historial de Notificaciones
1. Ve a la pestaña "📋 Historial"
2. Revisa las últimas 5 notificaciones de programas nuevos
3. Click derecho en cualquier notificación para copiar la IP

## 🛠️ Tecnologías Utilizadas

- **C# / .NET Framework 4.7.2**
- **Windows Forms**
- **System.Net.NetworkInformation** - Para monitoreo de red
- **System.Diagnostics** - Para información de procesos
- **netsh** - Para gestión de firewall
- **ip-api.com** - Para geolocalización de IPs

## 📸 Capturas de Pantalla

<img width="1632" height="938" alt="image" src="https://github.com/user-attachments/assets/b69563e6-a475-40ec-80aa-bcb796f10e58" />


## 🔒 Seguridad y Privacidad

- **Sin Telemetría**: MonitorSur no envía datos a servidores externos (excepto para geolocalización de IPs públicas)
- **Local First**: Todos los datos se procesan localmente
- **Open Source**: Código abierto para transparencia total
- **Permisos Mínimos**: Solo requiere permisos de administrador para funciones de firewall

## 🤝 Contribuciones

Las contribuciones son bienvenidas. Por favor:

1. Fork el proyecto
2. Crea una rama para tu feature (`git checkout -b feature/AmazingFeature`)
3. Commit tus cambios (`git commit -m 'Add some AmazingFeature'`)
4. Push a la rama (`git push origin feature/AmazingFeature`)
5. Abre un Pull Request

## 📝 Licencia

Este proyecto está bajo la Licencia MIT. Ver el archivo `LICENSE` para más detalles.

## 👤 Autor

**@souuljaaa**

- Telegram: [@souuljaaa](https://t.me/souuljaaa)

## 🙏 Agradecimientos

- ip-api.com por el servicio de geolocalización gratuito
- Comunidad de desarrolladores de .NET

## 📞 Soporte

Si encuentras algún problema o tienes sugerencias:

1. Abre un [Issue](https://github.com/tu-usuario/MonitorSur/issues)
2. Contacta al autor en Telegram: [@souuljaaa](https://t.me/souuljaaa)

## 🗺️ Roadmap

- [ ] Soporte para IPv6
- [ ] Exportación de reportes (CSV, JSON)
- [ ] Gráficos de uso de red
- [ ] Alertas personalizables
- [ ] Modo oscuro/claro configurable
- [ ] Soporte multi-idioma
- [ ] API REST para integraciones

---

⭐ Si te gusta este proyecto, ¡dale una estrella en GitHub!

