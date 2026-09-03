<script setup lang="ts">
/**
 * Generic Import wizard - Upload -> Preview/Validation Report -> Confirm Commit -> Result, plus an
 * error-report download link and a Rollback action on a committed batch. Entirely EntityKey-driven so any
 * current or future IImportableEntityProvider (not just the platform's own demo
 * Core.RolePermissionAssignment provider) can reuse this exact page - it never hardcodes column shapes or
 * business rules, only renders whatever the backend's generic ImportBatchDto/ImportValidationReportDto
 * already describe.
 */
import { ref } from 'vue'
import FileUpload from 'primevue/fileupload'
import Dropdown from 'primevue/dropdown'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Tag from 'primevue/tag'
import Button from 'primevue/button'
import Message from 'primevue/message'
import { importsApi } from '../api'
import type { ImportBatchDto, ImportFileFormat, ImportValidationReportDto } from '../types'

type WizardStep = 'upload' | 'preview' | 'result'

const entityKey = ref('Core.RolePermissionAssignment')
const format = ref<ImportFileFormat>('Csv')
const formatOptions: ImportFileFormat[] = ['Csv', 'Excel']

const step = ref<WizardStep>('upload')
const batchId = ref<string | null>(null)
const validationReport = ref<ImportValidationReportDto | null>(null)
const batch = ref<ImportBatchDto | null>(null)
const busy = ref(false)
const errorMessage = ref<string | null>(null)

async function onUpload(event: { files: File | File[] }) {
  const file = Array.isArray(event.files) ? event.files[0] : event.files
  if (!file) {
    return
  }

  busy.value = true
  errorMessage.value = null
  try {
    batchId.value = await importsApi.upload(entityKey.value, format.value, file)
    validationReport.value = await importsApi.validate(batchId.value)
    step.value = 'preview'
  } catch (error) {
    errorMessage.value = extractErrorMessage(error)
  } finally {
    busy.value = false
  }
}

async function onConfirmCommit() {
  if (!batchId.value) {
    return
  }

  busy.value = true
  errorMessage.value = null
  try {
    batch.value = await importsApi.commit(batchId.value)
    step.value = 'result'
  } catch (error) {
    errorMessage.value = extractErrorMessage(error)
  } finally {
    busy.value = false
  }
}

async function onRollback() {
  if (!batchId.value) {
    return
  }

  busy.value = true
  errorMessage.value = null
  try {
    batch.value = await importsApi.rollback(batchId.value)
  } catch (error) {
    errorMessage.value = extractErrorMessage(error)
  } finally {
    busy.value = false
  }
}

function startOver() {
  step.value = 'upload'
  batchId.value = null
  validationReport.value = null
  batch.value = null
  errorMessage.value = null
}

function extractErrorMessage(error: unknown): string {
  const axiosError = error as { response?: { data?: { message?: string } } }
  return axiosError.response?.data?.message ?? 'An unexpected error occurred.'
}
</script>

<template>
  <div class="import-wizard">
    <h1>Bulk Import</h1>

    <Message v-if="errorMessage" severity="error" :closable="false">{{ errorMessage }}</Message>

    <section v-if="step === 'upload'">
      <h2>1. Upload</h2>
      <div class="field">
        <label>Entity Key</label>
        <input v-model="entityKey" placeholder="e.g. Core.RolePermissionAssignment" />
      </div>
      <div class="field">
        <label>File Format</label>
        <Dropdown v-model="format" :options="formatOptions" />
      </div>
      <FileUpload
        mode="basic"
        :auto="true"
        :multiple="false"
        accept=".csv,.xlsx"
        :customUpload="true"
        chooseLabel="Choose File"
        @uploader="onUpload"
        :disabled="busy"
      />
    </section>

    <section v-else-if="step === 'preview' && validationReport">
      <h2>2. Validation Report</h2>
      <p>
        Total rows: {{ validationReport.totalRowCount }} - Valid: {{ validationReport.validRowCount }} - Invalid:
        {{ validationReport.invalidRowCount }}
      </p>

      <DataTable :value="validationReport.rows" dataKey="rowNumber">
        <Column field="rowNumber" header="Row" />
        <Column header="Status">
          <template #body="{ data }">
            <Tag :value="data.isValid ? 'Valid' : 'Invalid'" :severity="data.isValid ? 'success' : 'danger'" />
          </template>
        </Column>
        <Column header="Duplicate">
          <template #body="{ data }">
            <span v-if="data.isDuplicateWithinFile">Within file</span>
            <span v-else-if="data.isDuplicateWithExisting">Against existing data</span>
          </template>
        </Column>
        <Column header="Errors">
          <template #body="{ data }">{{ data.fieldErrors.join('; ') }}</template>
        </Column>
      </DataTable>

      <div class="actions">
        <a v-if="batchId" :href="importsApi.errorReportUrl(batchId)" target="_blank" rel="noopener">
          <Button label="Download Error Report" icon="pi pi-download" severity="secondary" outlined />
        </a>
        <Button
          label="Confirm Commit"
          icon="pi pi-check"
          :disabled="busy || validationReport.validRowCount === 0"
          @click="onConfirmCommit"
        />
        <Button label="Cancel" severity="secondary" text @click="startOver" />
      </div>
    </section>

    <section v-else-if="step === 'result' && batch">
      <h2>3. Result</h2>
      <Tag :value="batch.status" :severity="batch.status === 'Committed' ? 'success' : batch.status === 'RolledBack' ? 'warning' : 'danger'" />
      <p>Committed rows: {{ batch.committedRowCount }} - Failed rows: {{ batch.failedRowCount }}</p>

      <DataTable :value="batch.rows" dataKey="rowNumber">
        <Column field="rowNumber" header="Row" />
        <Column field="operation" header="Operation" />
        <Column field="entityId" header="Entity Id" />
        <Column field="errorMessage" header="Error" />
        <Column header="Rolled Back">
          <template #body="{ data }">
            <Tag v-if="data.isRolledBack" value="Yes" severity="warning" />
          </template>
        </Column>
      </DataTable>

      <div class="actions">
        <a :href="importsApi.errorReportUrl(batch.id)" target="_blank" rel="noopener">
          <Button label="Download Error Report" icon="pi pi-download" severity="secondary" outlined />
        </a>
        <Button
          v-if="batch.status === 'Committed'"
          label="Rollback"
          icon="pi pi-undo"
          severity="danger"
          :disabled="busy"
          @click="onRollback"
        />
        <Button label="Start New Import" severity="secondary" @click="startOver" />
      </div>
    </section>
  </div>
</template>

<style scoped>
.field {
  margin-bottom: 1rem;
}
.field label {
  display: block;
  margin-bottom: 0.25rem;
  font-weight: 600;
}
.actions {
  display: flex;
  gap: 0.5rem;
  margin-top: 1rem;
}
</style>
