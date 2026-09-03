<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import { useAuthStore } from '../../../../../stores/auth'
import { reportDefinitionsApi } from '../api'
import { reportExecutionsApi } from '../../report-executions/api'
import type { ReportDefinitionDto } from '../types'

const props = defineProps<{ id: string }>()
const router = useRouter()
const auth = useAuthStore()

const definition = ref<ReportDefinitionDto | null>(null)
const loading = ref(false)
const running = ref(false)

async function load() {
  loading.value = true
  try {
    definition.value = await reportDefinitionsApi.getById(props.id)
  } finally {
    loading.value = false
  }
}

async function activate() {
  await reportDefinitionsApi.activate(props.id)
  await load()
}

async function deactivate() {
  await reportDefinitionsApi.deactivate(props.id)
  await load()
}

async function archive() {
  await reportDefinitionsApi.archive(props.id)
  await load()
}

async function runNow() {
  running.value = true
  try {
    await reportExecutionsApi.run(props.id, {}, 'Csv')
    router.push('/core/reporting/executions')
  } finally {
    running.value = false
  }
}

onMounted(load)
</script>

<template>
  <div v-if="definition" class="report-definition-detail">
    <div class="report-definition-detail__header">
      <h1>{{ definition.name }}</h1>
      <Tag :value="definition.status" />
    </div>

    <p>{{ definition.description }}</p>
    <p><strong>Code:</strong> {{ definition.code }}</p>
    <p><strong>Data Provider:</strong> {{ definition.providerKey }}</p>

    <h3>Template Columns</h3>
    <ul>
      <li v-for="column in definition.template.columns" :key="column.fieldName">
        {{ column.displayLabel }} ({{ column.fieldName }})
      </li>
    </ul>

    <h3>Parameters</h3>
    <ul>
      <li v-for="parameter in definition.parameters" :key="parameter.id">
        {{ parameter.name }} - {{ parameter.dataType }} {{ parameter.required ? '(required)' : '' }}
      </li>
    </ul>

    <div class="report-definition-detail__actions">
      <Button
        v-if="definition.status === 'Active'"
        label="Run Now"
        icon="pi pi-play"
        :loading="running"
        :disabled="!auth.hasPermission('Reporting.Execution.Run')"
        @click="runNow"
      />
      <Button
        v-if="definition.status !== 'Active' && auth.hasPermission('Reporting.Definition.Activate')"
        label="Activate"
        @click="activate"
      />
      <Button
        v-if="definition.status === 'Active' && auth.hasPermission('Reporting.Definition.Deactivate')"
        label="Deactivate"
        severity="warn"
        @click="deactivate"
      />
      <Button
        v-if="definition.status === 'Inactive' && auth.hasPermission('Reporting.Definition.Archive')"
        label="Archive"
        severity="danger"
        @click="archive"
      />
    </div>
  </div>
</template>

<style scoped>
.report-definition-detail__header {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  margin-bottom: 1rem;
}
.report-definition-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin-top: 1rem;
}
</style>
