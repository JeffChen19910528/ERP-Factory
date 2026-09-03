<script setup lang="ts">
import { onMounted, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import InputText from 'primevue/inputtext'
import Select from 'primevue/select'
import { useAuthStore } from '../../../../../stores/auth'
import { dashboardDefinitionsApi } from '../api'
import type { DashboardDefinitionDto } from '../types'

const router = useRouter()
const auth = useAuthStore()
const definitions = ref<DashboardDefinitionDto[]>([])
const loading = ref(false)
const category = ref('')
const status = ref<string | null>(null)
const page = ref(1)
const pageSize = ref(20)
const totalRecords = ref(0)

const statusOptions = [
  { label: 'All', value: null },
  { label: 'Draft', value: 'Draft' },
  { label: 'Active', value: 'Active' },
  { label: 'Inactive', value: 'Inactive' },
  { label: 'Archived', value: 'Archived' }
]

async function load() {
  loading.value = true
  try {
    const result = await dashboardDefinitionsApi.search(page.value, pageSize.value, category.value || undefined, status.value || undefined)
    definitions.value = result.items
    totalRecords.value = result.totalCount
  } finally {
    loading.value = false
  }
}

function onPage(event: { page: number; rows: number }) {
  page.value = event.page + 1
  pageSize.value = event.rows
  load()
}

function onRowClick(event: { data: DashboardDefinitionDto }) {
  router.push(`/core/dashboards/${event.data.id}`)
}

watch([category, status], () => {
  page.value = 1
  load()
})

onMounted(load)
</script>

<template>
  <div class="dashboard-definition-list">
    <div class="dashboard-definition-list__header">
      <h1>Dashboards</h1>
      <Button
        v-if="auth.hasPermission('Dashboard.Definition.Create')"
        label="New Dashboard"
        icon="pi pi-plus"
        @click="router.push('/core/dashboards/new')"
      />
    </div>

    <div class="dashboard-definition-list__filters">
      <InputText v-model="category" placeholder="Category" />
      <Select v-model="status" :options="statusOptions" optionLabel="label" optionValue="value" placeholder="Status" />
    </div>

    <DataTable
      :value="definitions"
      :loading="loading"
      dataKey="id"
      lazy
      paginator
      :rows="pageSize"
      :totalRecords="totalRecords"
      :first="(page - 1) * pageSize"
      @page="onPage"
      @row-click="onRowClick"
    >
      <Column field="code" header="Code" />
      <Column field="name" header="Name" />
      <Column field="category" header="Category" />
      <Column header="Widgets">
        <template #body="{ data }">{{ data.widgets.length }}</template>
      </Column>
      <Column field="status" header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" />
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.dashboard-definition-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1rem;
}
.dashboard-definition-list__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
}
</style>
