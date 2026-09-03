<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import { cycleCountPlansApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import type { CycleCountPlanDto } from '../types'

const router = useRouter()
const auth = useAuthStore()
const plans = ref<CycleCountPlanDto[]>([])
const loading = ref(false)

async function load() {
  loading.value = true
  try {
    const result = await cycleCountPlansApi.search()
    plans.value = result.items
  } finally {
    loading.value = false
  }
}

onMounted(load)
</script>

<template>
  <div class="cycle-count-list">
    <div class="cycle-count-list__header">
      <h1>Cycle Counts</h1>
      <Button
        v-if="auth.hasPermission('Inventory.CycleCount.Create')"
        label="New Cycle Count Plan"
        icon="pi pi-plus"
        @click="router.push('/inventory/cycle-counts/new')"
      />
    </div>

    <DataTable
      :value="plans"
      :loading="loading"
      dataKey="id"
      @row-click="(e) => router.push(`/inventory/cycle-counts/${e.data.id}`)"
    >
      <Column field="code" header="Code" />
      <Column field="warehouseId" header="Warehouse" />
      <Column field="planDate" header="Plan Date" />
      <Column field="plannedByName" header="Planned By" />
      <Column field="status" header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" />
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.cycle-count-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1rem;
}
</style>
