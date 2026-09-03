<script setup lang="ts">
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import InputText from 'primevue/inputtext'
import Select from 'primevue/select'
import Button from 'primevue/button'
import { reportSchedulesApi } from '../api'
import type { ReportOutputFormat } from '../../report-executions/types'

const router = useRouter()

const reportDefinitionId = ref('')
const name = ref('')
const cronExpression = ref('0 0 * * *')
const outputFormat = ref<ReportOutputFormat>('Csv')
const recipientEmail = ref('')
const parametersJson = ref('{}')
const submitting = ref(false)
const error = ref<string | null>(null)

const formatOptions: ReportOutputFormat[] = ['Csv', 'Excel', 'Pdf']

async function submit() {
  error.value = null
  submitting.value = true
  try {
    const parameters = JSON.parse(parametersJson.value) as Record<string, string>

    await reportSchedulesApi.create({
      reportDefinitionId: reportDefinitionId.value,
      name: name.value,
      cronExpression: cronExpression.value,
      parameters,
      outputFormat: outputFormat.value,
      recipientEmail: recipientEmail.value
    })

    router.push('/core/reporting/schedules')
  } catch (e) {
    error.value = e instanceof Error ? e.message : 'Failed to create report schedule.'
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <div class="report-schedule-create">
    <h1>New Report Schedule</h1>

    <div class="field">
      <label>Report Definition Id</label>
      <InputText v-model="reportDefinitionId" />
    </div>
    <div class="field">
      <label>Name</label>
      <InputText v-model="name" />
    </div>
    <div class="field">
      <label>CRON Expression</label>
      <InputText v-model="cronExpression" placeholder="0 0 * * *" />
    </div>
    <div class="field">
      <label>Output Format</label>
      <Select v-model="outputFormat" :options="formatOptions" />
    </div>
    <div class="field">
      <label>Recipient Email</label>
      <InputText v-model="recipientEmail" />
    </div>
    <div class="field">
      <label>Fixed Parameters (JSON)</label>
      <InputText v-model="parametersJson" />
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
  max-width: 480px;
}
.error {
  color: var(--p-red-500, #dc2626);
}
</style>
