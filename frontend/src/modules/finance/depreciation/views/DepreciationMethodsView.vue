<script setup lang="ts">
import { onMounted, ref } from 'vue'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Tag from 'primevue/tag'
import { depreciationReferenceApi } from '../api'
import type { DepreciationMethodMetadataDto } from '../types'

const methods = ref<DepreciationMethodMetadataDto[]>([])
const loading = ref(false)

async function load() {
  loading.value = true
  try {
    methods.value = await depreciationReferenceApi.getMethods()
  } finally {
    loading.value = false
  }
}

onMounted(load)
</script>

<template>
  <div class="depreciation-methods">
    <h1>Depreciation Methods</h1>
    <p class="depreciation-methods__hint">
      The four Depreciation calculation methods supported by the Calculation Engine. This is fixed reference
      data, not editable master data - a Depreciation Schedule's Method selector uses these Required/Optional
      parameter flags to decide which fields it needs.
    </p>

    <DataTable :value="methods" :loading="loading" dataKey="method">
      <Column field="displayName" header="Method" />
      <Column header="Description">
        <template #body="{ data }">{{ data.description }}</template>
      </Column>
      <Column header="Useful Life (Months)">
        <template #body="{ data }">
          <Tag :value="data.requiresUsefulLifeMonths ? 'Required' : 'Not Used'" :severity="data.requiresUsefulLifeMonths ? 'info' : 'secondary'" />
        </template>
      </Column>
      <Column header="Depreciation Rate">
        <template #body="{ data }">
          <Tag :value="data.requiresDepreciationRate ? 'Required' : 'Not Used'" :severity="data.requiresDepreciationRate ? 'info' : 'secondary'" />
        </template>
      </Column>
      <Column header="Total Production Units">
        <template #body="{ data }">
          <Tag
            :value="data.requiresTotalProductionUnits ? 'Required' : 'Not Used'"
            :severity="data.requiresTotalProductionUnits ? 'info' : 'secondary'"
          />
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.depreciation-methods__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1rem;
}
</style>
