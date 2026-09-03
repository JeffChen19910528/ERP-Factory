<script setup lang="ts">
/**
 * Generic Export page - pick an EntityKey (any registered IReportDataProvider, reused unchanged for bulk
 * export - see backend README) + optional filter parameters -> download. Kept deliberately generic/
 * EntityKey-driven rather than hardcoding the platform's own Core.AuditLog demo target, matching the
 * Import wizard's own reusability stance.
 */
import { reactive, ref } from 'vue'
import Dropdown from 'primevue/dropdown'
import Button from 'primevue/button'
import Message from 'primevue/message'
import { exportsApi } from '../api'
import type { ExportFileFormat } from '../types'

const entityKey = ref('Core.AuditLog')
const format = ref<ExportFileFormat>('Csv')
const formatOptions: ExportFileFormat[] = ['Csv', 'Excel']

const parameters = reactive<Record<string, string>>({ moduleName: '', entityName: '', fromDate: '', toDate: '' })

const busy = ref(false)
const errorMessage = ref<string | null>(null)

function nonEmptyParameters(): Record<string, string> {
  return Object.fromEntries(Object.entries(parameters).filter(([, value]) => value.trim().length > 0))
}

async function onRunSync() {
  busy.value = true
  errorMessage.value = null
  try {
    const blob = await exportsApi.run(entityKey.value, nonEmptyParameters(), format.value)
    const url = URL.createObjectURL(blob)
    const link = document.createElement('a')
    link.href = url
    link.download = `${entityKey.value}.${format.value === 'Excel' ? 'xlsx' : 'csv'}`
    link.click()
    URL.revokeObjectURL(url)
  } catch (error) {
    const axiosError = error as { response?: { data?: { message?: string } } }
    errorMessage.value = axiosError.response?.data?.message ?? 'An unexpected error occurred.'
  } finally {
    busy.value = false
  }
}
</script>

<template>
  <div class="export-run">
    <h1>Bulk Export</h1>

    <Message v-if="errorMessage" severity="error" :closable="false">{{ errorMessage }}</Message>

    <div class="field">
      <label>Entity Key</label>
      <input v-model="entityKey" placeholder="e.g. Core.AuditLog" />
    </div>

    <div class="field">
      <label>Format</label>
      <Dropdown v-model="format" :options="formatOptions" />
    </div>

    <fieldset>
      <legend>Filter Parameters (optional)</legend>
      <div class="field">
        <label>Module Name</label>
        <input v-model="parameters.moduleName" />
      </div>
      <div class="field">
        <label>Entity Name</label>
        <input v-model="parameters.entityName" />
      </div>
      <div class="field">
        <label>From Date</label>
        <input v-model="parameters.fromDate" type="date" />
      </div>
      <div class="field">
        <label>To Date</label>
        <input v-model="parameters.toDate" type="date" />
      </div>
    </fieldset>

    <Button label="Run Export" icon="pi pi-download" :disabled="busy" @click="onRunSync" />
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
</style>
