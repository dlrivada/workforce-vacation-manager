# ADR-010: Plataforma Node.js 18 para Pilot-0

**Estado:** Aceptado

**Fecha:** 2024-09-01

**Decisores:** Equipo de arquitectura

**Historia Técnica:** Selección de plataforma para implementación base

---

## Contexto

Para la implementación base (Pilot-0), necesitamos una plataforma que:

- Permita prototipado rápido e iteración
- Tenga fuerte soporte de ecosistema para APIs REST
- Se integre bien con MongoDB
- Sea familiar para el equipo de desarrollo
- Permita validación rápida de requisitos de negocio

La base sirve como implementación de referencia para:

1. Validar el modelo de dominio de asignación de vacaciones
2. Demostrar funcionalidad básica
3. Documentar problemas arquitectónicos surgidos de patrones pre-modernos
4. Proporcionar un punto de comparación para implementaciones modernas (piloto-NodeJs, piloto-Net)

Contexto del equipo:

- Fuerte experiencia en JavaScript/Node.js
- Comprensión inicial limitada del dominio de asignación de vacaciones
- Necesidad de ciclos de retroalimentación rápidos durante descubrimiento de requisitos

---

## Decisión

Usar **Node.js 18 LTS** con **JavaScript simple** (ES6+) para Pilot-0:

- **Runtime:** Node.js 18.x LTS (soporte a largo plazo)
- **Lenguaje:** JavaScript (no TypeScript) para minimizar configuración inicial
- **Sistema de Módulos:** Módulos ES (`"type": "module"` en package.json)
- **Framework Web:** Express.js 4.x para enrutamiento HTTP
- **Driver de Base de Datos:** Driver nativo de MongoDB 4.x
- **Testing:** Mocha + Chai para tests unitarios/integración
- **Gestión de Procesos:** Docker con imagen base node:18-alpine

```javascript
// Ejemplo de estructura de endpoint
import express from 'express';
import { allocateDay } from './services/allocation.js';

const app = express();

app.post('/requests/day', async (req, res) => {
  const { deptIdHex, day, empIdHex } = req.body;
  const result = await allocateDay(deptIdHex, day, empIdHex);
  res.json(result);
});

app.listen(3001, () => console.log('Pilot-0 API on port 3001'));
```

---

## Consecuencias

### Consecuencias Positivas

- **Desarrollo Rápido**: Boilerplate mínimo, ciclos de iteración rápidos
- **Ecosistema Grande**: npm proporciona paquetes maduros para todas las necesidades (express, mongodb, prometheus)
- **E/S Asíncrona**: El event loop no bloqueante maneja peticiones concurrentes eficientemente
- **Curva de Aprendizaje Baja**: Equipo familiar con patrones JavaScript
- **Integración Docker**: Contenedores ligeros con node:18-alpine (~100MB)
- **Listo para Observabilidad**: prom-client para métricas Prometheus, winston para logging

### Consecuencias Negativas

- **Sin Seguridad de Tipos**: JavaScript sin tipos lleva a errores en tiempo de ejecución que TypeScript capturaría en tiempo de compilación
- **Refactorización Propensa a Errores**: Renombrar, mover funciones es arriesgado sin soporte IDE
- **Contratos Implícitos**: Los contratos de API no son forzados por el sistema de tipos
- **Sorpresas en Runtime**: Propagación de `undefined`, problemas de tipado dinámico descubiertos tarde
- **Soporte IDE Limitado**: Auto-completado y refactorización menos confiable que lenguajes con tipos estáticos

### Consecuencias Neutrales

- **Ruta de Migración**: piloto-NodeJs usa TypeScript, abordando preocupaciones de seguridad de tipos
- **Valor de Documentación**: Las limitaciones de JavaScript de Pilot-0 se convierten en momentos de enseñanza sobre el valor de sistemas de tipos
- **Línea Base de Rendimiento**: El rendimiento del event loop de un solo hilo establece punto de comparación

---

## Alternativas Consideradas

### Alternativa 1: TypeScript + Node.js

**Ventajas:**

- Seguridad de tipos captura errores en tiempo de compilación
- Mejor soporte IDE (auto-completado, refactorización)
- Código auto-documentado con interfaces
- Mantenimiento y refactorización más fáciles

**Desventajas:**

- Paso de build adicional (compilación tsc)
- Configuración inicial más larga (tsconfig.json, definiciones de tipos)
- Iteración más lenta durante fase de descubrimiento de requisitos
- Curva de aprendizaje para miembros del equipo nuevos en TypeScript

**Por qué se rechazó:** Pilot-0 prioriza velocidad de desarrollo inicial. La seguridad de tipos es crítica para producción pero añade sobrecarga durante prototipado. piloto-NodeJs usa TypeScript para demostrar beneficios una vez que los requisitos son estables.

### Alternativa 2: Python + Flask

**Ventajas:**

- Sintaxis concisa y legible
- Bibliotecas de procesamiento de datos fuertes
- Buena integración con MongoDB (pymongo)
- Tipado dinámico como JavaScript

**Desventajas:**

- Equipo menos experimentado con Python
- Rendimiento HTTP más lento que Node.js en cargas de trabajo asíncronas
- Modelo asíncrono diferente (asyncio) requiere aprendizaje
- Ecosistema de observabilidad menos maduro para Prometheus

**Por qué se rechazó:** La experiencia del equipo en Node.js supera los beneficios de Python. El modelo de E/S asíncrona de Node.js es más adecuado para cargas de trabajo API de alta concurrencia.

### Alternativa 3: .NET + C#

**Ventajas:**

- Sistema de tipos fuerte
- Alto rendimiento
- Excelentes herramientas (Visual Studio, Rider)
- LINQ para consultas de datos

**Desventajas:**

- Fase de prototipado mucho más lenta
- Runtime e imágenes de contenedor más pesadas
- Equipo no familiarizado con C# y ecosistema .NET
- Excesivo para implementación base

**Por qué se rechazó:** Las fortalezas de .NET (rendimiento, seguridad de tipos) son innecesarias para base y ralentizan el prototipado. piloto-Net aprovecha .NET para implementación de grado de producción.

---

## Notas de Implementación

- **Dockerfile:**

  ```dockerfile
  FROM node:18-alpine
  WORKDIR /app
  COPY package*.json ./
  RUN npm ci --only=production
  COPY . .
  CMD ["node", "src/index.js"]
  ```

- **Dependencias Clave:**
  - `express@4.18.x` - Framework web
  - `mongodb@4.17.x` - Driver de base de datos
  - `prom-client@14.x` - Métricas Prometheus
  - `winston@3.x` - Logging estructurado

- **Flujo de Trabajo de Desarrollo:**

  ```bash
  npm install          # Instalar dependencias
  npm test             # Ejecutar tests Mocha
  npm start            # Iniciar servidor (puerto 3001)
  ```

- **Integración Docker Compose:**
  - Depende del contenedor MongoDB
  - Expone puerto 3001
  - Se conecta al stack de observabilidad (Prometheus, Loki)

**Cronología:**

- 2024-09-01: Node.js 18 seleccionado, app Express inicializada
- 2024-09-10: Todos los endpoints core implementados
- 2024-10-01: Tests pasando, condiciones de carrera documentadas
- 2024-11-15: Comienza comparación con piloto-NodeJs (TypeScript)

---

## Decisiones Relacionadas

- [ADR-019](019-mongodb-for-pilot0.md) - La elección de base de datos MongoDB complementa Node.js
- [ADR-021](021-express-framework-nodejs.md) - Selección de framework web Express.js
- [ADR-011](011-typescript-nodejs-pilot.md) - La adopción de TypeScript en piloto-NodeJs aborda limitaciones de Pilot-0
- [ADR-012](012-jest-testing-framework.md) - Testing con Jest en piloto-NodeJs vs Mocha en Pilot-0

---

## Referencias

- [Node.js 18 Documentation](https://nodejs.org/docs/latest-v18.x/api/)
- [Node.js Best Practices](https://github.com/goldbergyoni/nodebestpractices)
- [Express.js Guide](https://expressjs.com/en/guide/routing.html)
- [MongoDB Node.js Driver](https://mongodb.github.io/node-mongodb-native/)
- [Pilot-0 Implementation](../../../piloto-0/src/)
