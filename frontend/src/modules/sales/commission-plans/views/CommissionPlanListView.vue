<script setup lang="ts">
import { onMounted, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import InputText from 'primevue/inputtext'
import Select from 'primevue/select'
import { useAuthStore } from '../../../../stores/auth'
import { t } from '../../../../i18n/en'
import { commissionPlansApi } from '../api'
import type { CommissionPlanDto } from '../types'

const router = useRouter()
const auth = useAuthStore()
const plans = ref<CommissionPlanDto[]>([])
const loading = ref(false)
const code = ref('')
const status = ref<string | null>(null)
const page = ref(1)
const pageSize = ref(20)
const totalRecords = ref(0)

const statusOptions = [
  { label: 'All', value: null },
  { label: 'Draft', value: 'Draft' },
  { label: 'Active', value: 'Active' },
  { label: 'Inactive', value: 'Inactive' },
  { label: 'Expired', value: 'Expired' },
  { label: 'Archived', value: 'Archived' }
]

async function load() {
  loading.value = true
  try {
    const result = await commissionPlansApi.search(page.value, pageSize.value, status.value || undefined, code.value || undefined)
    plans.value = result.items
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

function onRowClick(event: { data: CommissionPlanDto }) {
  router.push(`/sales/commission-plans/${event.data.id}`)
}

watch([code, status], () => {
  page.value = 1
  load()
})

onMounted(load)
</script>

<template>
  <div class="commission-plan-list">
    <div class="commission-plan-list__header">
      <h1>{{ t('commissionPlan.listTitle') }}</h1>
      <Button
        v-if="auth.hasPermission('Sales.CommissionPlan.Create')"
        :label="t('commissionPlan.newPlan')"
        icon="pi pi-plus"
        @click="router.push('/sales/commission-plans/new')"
      />
    </div>

    <div class="commission-plan-list__filters">
      <InputText v-model="code" placeholder="Code" />
      <Select v-model="status" :options="statusOptions" optionLabel="label" optionValue="value" :placeholder="t('commissionPlan.filterByStatus')" />
    </div>

    <DataTable
      :value="plans"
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
      <Column field="code" :header="t('commissionPlan.code')" />
      <Column field="name" :header="t('commissionPlan.name')" />
      <Column field="priority" :header="t('commissionPlan.priority')" />
      <Column field="version" :header="t('commissionPlan.version')" />
      <Column field="status" :header="t('commissionPlan.status')">
        <template #body="{ data }">
          <Tag :value="data.status" />
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.commission-plan-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1rem;
}
.commission-plan-list__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
}
</style>
