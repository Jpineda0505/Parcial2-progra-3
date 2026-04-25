# Sistema de Gestión de Triaje Hospitalario (SGTH)

## 📋 Descripción General
Sistema API desarrollado en .NET 10 que gestiona el ingreso y priorización de pacientes en la sala de urgencias del Hospital General mediante un algoritmo de triaje avanzado.

---

## 🏗️ Estructura de Datos

### Modelo Paciente

```csharp
public class Paciente
{
    public string IdPaciente { get; set; }      // PAC-2026-XXX (PK, generado automáticamente)
    public string NombrePaciente { get; set; }  // Nombre completo del paciente
    public int NivelGravedad { get; set; }      // 1-5 (1: Estable, 5: Crítico)
    public string Estado { get; set; }          // En espera | Atendido | Derivado
    public string CarnetMedico { get; set; }    // Carnet del médico responsable
    public DateTime FechaIngreso { get; set; }  // Timestamp de ingreso (para ordenamiento)
}
```

### Base de Datos
- **Motor:** PostgreSQL
- **Tabla:** pacientes_19328
- **Conexión:** Configurada en `appsettings.json`

---

## SQL para crear la tabla

```sql
CREATE TABLE pacientes_19328 (
    IdPaciente VARCHAR(20) PRIMARY KEY,
    NombrePaciente VARCHAR(255) NOT NULL,
    NivelGravedad INT NOT NULL CHECK (NivelGravedad BETWEEN 1 AND 5),
    Estado VARCHAR(50) NOT NULL DEFAULT 'En espera' CHECK (Estado IN ('En espera', 'Atendido', 'Derivado')),
    CarnetMedico VARCHAR(50) NOT NULL,
    FechaIngreso TIMESTAMP NOT NULL
);
```

---

## ✅ Validaciones de Negocio

### 1. Validación de Autorización (POST)
**Regla:** El carnet del médico debe estar en la lista oficial.

**Carnets Válidos:**
- MED-1010
- MED-2020
- MED-3030
- MED-4040
- MED-5050

**Respuesta si falla:** `401 Unauthorized`

```json
{
  "mensaje": "Carnet del médico no autorizado"
}
```

### 2. Validación de Nivel de Gravedad
**Regla:** El nivel debe estar entre 1 y 5.

**Respuesta si falla:** `400 Bad Request`

```json
{
  "mensaje": "El nivel de gravedad debe estar entre 1 y 5"
}
```

### 3. Validación de Capacidad Crítica (POST)
**Regla:** Máximo 5 pacientes con Gravedad 5 en estado "En espera" simultáneamente.

**Respuesta si falla:** `400 Bad Request`

```json
{
  "mensaje": "Capacidad máxima alcanzada. Redirección inmediata a otro hospital sugerida"
}
```

---

## 🔄 Algoritmo de Ordenamiento

### Descripción
- **Tipo:** Burbuja (Bubble Sort)
- **Ubicación:** Método `OrdenarPacientesPorBurbuja()` en `PacientesController`
- **Criterio de orden:** Nivel de Gravedad (descendente: 5 → 1)

### Ejemplo de Salida Ordenada

| ID Paciente | Nombre | Gravedad | Estado |
|--|--|--|--|
| PAC-2026-005 | Pedro Sánchez | 5 | En espera |
| PAC-2026-006 | Elena Torres | 5 | En espera |
| PAC-2026-001 | Juan Pérez | 3 | En espera |
| PAC-2026-002 | María González | 2 | En espera |

---

## 📡 Endpoints de la API

### 1. Crear Paciente (POST)
```http
POST /api/pacientes
Content-Type: application/json

{
  "nombrePaciente": "Juan Pérez",
  "nivelGravedad": 3,
  "carnetMedico": "MED-1010"
}
```

**Respuesta (201 Created):**
```json
{
  "idPaciente": "PAC-2026-001",
  "nombrePaciente": "Juan Pérez",
  "nivelGravedad": 3,
  "estado": "En espera",
  "carnetMedico": "MED-1010"
}
```

### 2. Obtener Lista de Pacientes (GET)
```http
GET /api/pacientes
```

**Respuesta (200 OK):**
Retorna lista de pacientes ordenada por gravedad (descendente).

### 3. Obtener Paciente Específico (GET)
```http
GET /api/pacientes/PAC-2026-001
```

**Respuesta (200 OK):**
```json
{
  "idPaciente": "PAC-2026-001",
  "nombrePaciente": "Juan Pérez",
  "nivelGravedad": 3,
  "estado": "En espera",
  "carnetMedico": "MED-1010"
}
```

### 4. Actualizar Paciente (PUT)
```http
PUT /api/pacientes/PAC-2026-001
Content-Type: application/json

{
  "estado": "Atendido",
  "nivelGravedad": 2
}
```

### 5. Eliminar Paciente (DELETE)
```http
DELETE /api/pacientes/PAC-2026-001
```

---

## 🚀 Cómo Ejecutar

### Prerequisitos
- .NET 10 SDK instalado
- MySQL en Azure (ya configurado)
- VS Code o Visual Studio

### Pasos
1. **Compilar el proyecto:**
   ```bash
   dotnet build
   ```

2. **Aplicar migraciones (si es necesario):**
   ```bash
   dotnet ef database update
   ```

3. **Ejecutar la aplicación:**
   ```bash
   dotnet run
   ```

4. **Acceder a la API:**
   - Base URL: `https://localhost:7126`
   - Documentación OpenAPI: `https://localhost:7126/openapi`
   - Interfaz Scalar: `https://localhost:7126/scalar`

---

## 📝 Generación de IDs

El sistema genera automáticamente IDs de pacientes con el patrón **PAC-2026-XXX** donde:
- **PAC:** Prefijo fijo
- **2026:** Año del sistema
- **XXX:** Correlativo numérico (001, 002, 003, etc.)

**Ejemplo:** PAC-2026-001, PAC-2026-002, PAC-2026-003...

---

## 🔒 Seguridad

- ✅ Validación de autorización por carnet de médico
- ✅ Límite de capacidad para pacientes críticos
- ✅ Validación de estados permitidos
- ✅ Validación de rango de gravedad

---

## 📊 Casos de Prueba

Véase el archivo `pacientes.http` para ejemplos completos de uso y pruebas.

---

## 👨‍💻 Autor
Desarrollado como solución del Examen Práctico de Programación 3 - Parcial 2.
