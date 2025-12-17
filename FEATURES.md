# 📋 Lista Completa de Características - MonitorSur

## 🎯 Características Principales

### 1. 📊 Monitoreo de Procesos
- ✅ Lista de procesos activos ordenados por uso de memoria
- ✅ Información detallada: PID, nombre, memoria (MB), threads, handles
- ✅ Contador de conexiones por proceso
- ✅ Ruta completa del ejecutable
- ✅ Resaltado visual de procesos con conexiones activas
- ✅ Límite de 100 procesos más pesados para optimización

### 2. 🌐 Monitoreo de Conexiones de Red
- ✅ Visualización de conexiones TCP activas
- ✅ Visualización de listeners TCP/UDP
- ✅ Información completa: protocolo, direcciones local/remota, puertos, estado
- ✅ Asociación de conexiones con procesos (PID y nombre)
- ✅ Estados de conexión: ESTABLISHED, LISTENING, etc.
- ✅ Vista de todas las conexiones o filtrada por proceso
- ✅ Doble clic en proceso para ver solo sus conexiones

### 3. 🌍 Geolocalización de IPs
- ✅ Identificación automática del país de IPs remotas
- ✅ Cache inteligente para evitar consultas repetidas
- ✅ API: ip-api.com (gratuita)
- ✅ Manejo de IPs locales (192.168.x.x, 10.x.x.x, 172.x.x.x)
- ✅ Indicador "Consultando..." mientras se obtiene la información
- ✅ Actualización asíncrona sin bloquear la UI

### 4. 🔔 Sistema de Notificaciones
- ✅ Detección automática de programas nuevos
- ✅ Monitoreo durante primeros 10 segundos de ejecución
- ✅ Notificación con: nombre del programa, IP, puerto, país
- ✅ Ignorar navegadores web automáticamente
- ✅ Notificaciones en bandeja del sistema (tray icon)
- ✅ Historial de últimas 5 notificaciones
- ✅ Click derecho para copiar IP desde historial
- ✅ Opción para activar/desactivar notificaciones

### 5. 🔥 Gestión de Firewall de Windows
- ✅ Visualización de reglas de firewall creadas por MonitorSur
- ✅ Información de reglas: nombre, dirección, protocolo, IP remota, acción, estado
- ✅ Eliminación de reglas desde la interfaz
- ✅ Actualización manual de lista de reglas
- ✅ Bloqueo de IPs (entrada y salida simultáneamente)
- ✅ Historial de IPs bloqueadas manualmente
- ✅ Desbloqueo de IPs desde el historial
- ✅ Confirmaciones de seguridad antes de bloquear/desbloquear
- ✅ Requiere permisos de administrador

### 6. 🚫 Bloqueo de IPs
- ✅ Bloqueo bidireccional (entrada y salida)
- ✅ Validación de formato IPv4
- ✅ Creación automática de reglas de firewall
- ✅ Historial completo de IPs bloqueadas
- ✅ Información de reglas creadas (nombre, fecha/hora)
- ✅ Estado de bloqueo (Bloqueada/Desbloqueada)
- ✅ Desbloqueo con eliminación de reglas
- ✅ Menú contextual: copiar IP, desbloquear

### 7. 🔍 Sistema de Filtros y Búsqueda
- ✅ Búsqueda en tiempo real por:
  - Nombre de proceso
  - PID
  - Ruta del ejecutable
  - Dirección IP
  - Puerto
- ✅ Filtro: Solo procesos con conexiones
- ✅ Filtro: Solo conexiones establecidas
- ✅ Filtro: Solo conexiones en escucha (LISTENING)
- ✅ Filtro por país (dropdown dinámico)
- ✅ Combinación de múltiples filtros
- ✅ Actualización automática al cambiar filtros

### 8. 📋 Historiales
- ✅ **Historial de Notificaciones**:
  - Últimas 5 notificaciones
  - Información: fecha/hora, programa, IP, puerto, país, estado
  - Botón para limpiar historial
  - Menú contextual para copiar IP
  
- ✅ **Historial de IPs Bloqueadas**:
  - Lista completa de IPs bloqueadas manualmente
  - Información: IP, fecha/hora, reglas de entrada/salida, estado
  - Botón para desbloquear IP seleccionada
  - Actualización automática

### 9. ⚙️ Configuración y Opciones
- ✅ Auto-actualización cada 3 segundos (opcional)
- ✅ Agregar al inicio de Windows
- ✅ Mensaje de bienvenida al iniciar con Windows
- ✅ Ejecución en segundo plano (minimizar a bandeja)
- ✅ Menú contextual en bandeja del sistema
- ✅ Verificación automática de estado de inicio

### 10. 🎨 Interfaz de Usuario
- ✅ Diseño moderno con tema oscuro
- ✅ Navegación por pestañas:
  - 📊 Monitor (procesos y conexiones)
  - 🔥 Firewall (reglas)
  - 📋 Historial (notificaciones)
  - 🚫 Bloquear IP (bloqueo y historial)
- ✅ Colores intuitivos:
  - Verde: conexiones establecidas
  - Naranja: conexiones en escucha
  - Azul: procesos con conexiones
- ✅ Ordenamiento por columnas (click en encabezado)
- ✅ Botones con diseño moderno y efectos hover
- ✅ Textos legibles y tamaños adaptativos

### 11. 🔄 Actualización y Rendimiento
- ✅ Cache de resultados de netstat (3 segundos)
- ✅ Actualización asíncrona de geolocalización
- ✅ Monitoreo ligero de procesos nuevos (cada 5 segundos)
- ✅ Prevención de actualizaciones simultáneas
- ✅ Optimización para no bloquear la UI
- ✅ Manejo de errores y excepciones

### 12. 🛡️ Seguridad
- ✅ Validación de IPs antes de bloquear
- ✅ Confirmaciones antes de acciones críticas
- ✅ Manejo seguro de permisos de administrador
- ✅ Mensajes de error informativos
- ✅ Sin telemetría (excepto geolocalización de IPs públicas)

### 13. 📱 Funcionalidades Adicionales
- ✅ Información del programa (botón ℹ️)
- ✅ Créditos con enlace a Telegram
- ✅ Estado de actualización visible
- ✅ Botón de inicio para volver a vista principal
- ✅ Botón de actualización manual
- ✅ Cambio de vista entre procesos y conexiones

## 🎯 Casos de Uso

1. **Seguridad**: Detectar programas sospechosos conectándose a IPs desconocidas
2. **Monitoreo**: Ver qué procesos están usando la red
3. **Firewall**: Bloquear rápidamente IPs maliciosas
4. **Análisis**: Identificar conexiones a países específicos
5. **Debugging**: Encontrar procesos con conexiones activas
6. **Auditoría**: Mantener historial de notificaciones y bloqueos

## 🔧 Detalles Técnicos

- **Lenguaje**: C#
- **Framework**: .NET Framework 4.7.2
- **UI**: Windows Forms
- **APIs Externas**: 
  - ip-api.com (geolocalización)
- **Comandos del Sistema**:
  - netstat -ano (conexiones)
  - netsh advfirewall (firewall)
- **Almacenamiento**: En memoria (no persistente)
- **Threading**: Async/await para operaciones de red

## 📊 Métricas y Límites

- Máximo 100 procesos mostrados (ordenados por memoria)
- Cache de netstat: 3 segundos
- Historial de notificaciones: 5 entradas
- Monitoreo de procesos nuevos: 0-10 segundos después de inicio
- Timeout de geolocalización: 5 segundos
- Intervalo de auto-actualización: 3 segundos
- Intervalo de monitoreo de procesos: 5 segundos

