# Editor visual del formulario — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans. Steps use checkbox (`- [ ]`) syntax.

**Goal:** Sustituir el JSON a mano por un editor de campos con prediseñados, manteniendo el JSON como pestaña avanzada.
**Architecture:** Lógica pura en `domain/formBuilder.ts` (slug, nombres únicos, prediseñados, validación, serialización) y un componente `components/FormBuilder.tsx` controlado (`fields` + `onChange`). `LandingEditor` mantiene el texto JSON como fuente de verdad y deriva la lista de él.
**Tech Stack:** el mismo del frontend (React 18, TS, Vitest, Testing Library).
**Spec:** `docs/superpowers/specs/2026-12-17-form-builder-design.md`

## Global Constraints
- La API no cambia; el JSON generado sigue el formato de `formSchema.ts`.
- Textos en español. Sin librerías nuevas.

## Review Focus
1. Etiquetas con tildes, eñes, símbolos o vacías → `name` válido y único (Task 1).
2. Dos campos con la misma etiqueta → nombres distintos (`_2`) (Task 1).
3. Cambiar a la pestaña JSON, romperlo y volver → la lista no se pierde ni se pisa; Guardar desactivado (Task 3).
4. Landing antigua con la forma corta `{"fields":["a"]}` → se abre en la lista y se guarda en formato completo (Task 3).
5. Borrar el último campo → error "Añade al menos un campo" (Task 1/2).

---

### Task 1: Lógica pura del constructor
**Files:** Create `src/domain/formBuilder.ts`, `src/domain/formBuilder.test.ts`
**Produces:**
- `slugify(label: string): string`
- `uniqueName(base: string, taken: string[]): string`
- `FIELD_TYPE_LABELS: Record<FieldType, string>`
- `PRESETS: { id: string; label: string; fields: FormField[] }[]` (ids: nombre, email, telefono, ubicacion, documento, mensaje, novedades)
- `presetUsed(preset, fields): boolean`
- `addFields(fields, newOnes): FormField[]` (renombra los repetidos con uniqueName)
- `relabel(fields, index, label): FormField[]` (actualiza label y name único)
- `validateBuilder(fields): { general?: string; byIndex: Record<number, string> }`
- `serializeFields(fields): string` (JSON con 2 espacios; `options` solo en select)

- [ ] Tests: `slugify('Nombre completo')==='nombre_completo'`; `slugify('¿Año de nacimiento?')==='ano_de_nacimiento'`; `slugify('!!!')==='campo'`; `uniqueName('email',['email','email_2'])==='email_3'`; `relabel` con etiqueta repetida da `_2`; preset "ubicacion" añade pais+ciudad y `presetUsed` true después; validaciones: etiqueta vacía, select sin opciones, lista vacía → "Añade al menos un campo", ciudad sin país → "El campo Ciudad necesita un campo País"; `serializeFields` → `parseFormDefinition` devuelve los mismos campos (ida y vuelta).
- [ ] FAIL → implementar → PASS → commit.

### Task 2: Componente FormBuilder
**Files:** Create `src/components/FormBuilder.tsx`, `src/components/FormBuilder.test.tsx`
**Consumes:** Task 1. **Produces:** `<FormBuilder fields={FormField[]} onChange={(f: FormField[]) => void} />`
- [ ] Tests: pulsar "+ Correo" llama onChange con el campo email y el botón queda deshabilitado; editar la etiqueta cambia label y name; cambiar tipo a "Lista de opciones" muestra el editor de opciones y añadir "Pro" lo guarda; subir/bajar reordena; eliminar quita; los errores de validación salen en la fila (texto del Task 1); botones con nombres accesibles ("Subir Correo", "Eliminar Correo").
- [ ] FAIL → implementar → PASS → commit.

### Task 3: Integración en LandingEditor
**Files:** Modify `src/features/landings/LandingEditor.tsx`, `src/features/landings/landings.test.tsx`
- [ ] Tests: pestañas "Campos" y "Avanzado (JSON)" (role tab); añadir un campo con un prediseñado actualiza la vista previa y el JSON; romper el JSON en Avanzado → en Campos sale "Corrige el JSON en la pestaña Avanzado para seguir con el editor visual" y Guardar desactivado; landing existente con JSON roto abre en Avanzado; landing con forma corta se guarda con formato completo; errores del constructor desactivan Guardar. Ajustar los tests existentes que escribían en el textarea (ahora en la pestaña Avanzado).
- [ ] FAIL → implementar → PASS → actualizar README del frontend (sección del formulario) → commit.
