<script setup lang="ts">
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import InputText from 'primevue/inputtext'
import Textarea from 'primevue/textarea'
import Button from 'primevue/button'
import { reportDefinitionsApi } from '../api'
import type { ReportParameterInput, ReportTemplateColumn } from '../types'

const router = useRouter()

const code = ref('')
const name = ref('')
const description = ref('')
const providerKey = ref('Core.AuditLog')
const submitting = ref(false)
const error = ref<string | null>(null)

// A report definition's template/parameters are edited as raw JSON in this minimal admin editor -
// a richer drag-and-drop column/parameter builder is a documented follow-up (see module README).
const columnsJson = ref('[\n  { "fieldName": "ActorName", "displayLabel": "Actor", "order": 1, "format": null }\n]')
const parametersJson = ref('[\n  { "name": "entityName", "dataType": "String", "required": false, "defaultValue": null }\n]')

async function submit() {
  error.value = null
  submitting.value = true
  try {
    const columns = JSON.parse(columnsJson.value) as ReportTemplateColumn[]
    const parameters = JSON.parse(parametersJson.value) as ReportParameterInput[]

    const id = await reportDefinitionsApi.create({
      code: code.value,
      name: name.value,
      description: description.value || null,
      providerKey: providerKey.value,
      template: { columns, groupByFields: [], sortByField: null, sortDescending: false },
      parameters
    })

    router.push(`/core/reporting/definitions/${id}`)
  } catch (e) {
    error.value = e instanceof Error ? e.message : 'Failed to create report definition.'
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <div class="report-definition-create">
    <h1>New Report Definition</h1>

    <div class="field">
      <label>Code</label>
      <InputText v-model="code" />
    </div>
    <div class="field">
      <label>Name</label>
      <InputText v-model="name" />
    </div>
    <div class="field">
      <label>Description</label>
      <Textarea v-model="description" rows="2" />
    </div>
    <div class="field">
      <label>Data Provider Key</label>
      <InputText v-model="providerKey" placeholder="Core.AuditLog" />
    </div>
    <div class="field">
      <label>Template Columns (JSON)</label>
      <Textarea v-model="columnsJson" rows="6" />
    </div>
    <div class="field">
      <label>Parameters (JSON)</label>
      <Textarea v-model="parametersJson" rows="6" />
    </div>

    <p v-if="error" class="error">{{ error }}</p>

    <Button label="Create" :loading="submitting" @click="submit" />
  </div>
</template>

<style scoped>
.field {
  margin-bottom: 1rem;
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  max-width: 640px;
}
.error {
  color: var(--p-red-500, #dc2626);
}
</style>
