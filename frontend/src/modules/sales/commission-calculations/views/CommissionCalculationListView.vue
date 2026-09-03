<script setup lang="ts">
import { onMounted, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Tag from 'primevue/tag'
import Select from 'primevue/select'
import { t } from '../../../../i18n/en'
import { commissionCalculationsApi } from '../api'
import type { CommissionCalculationDto } from '../types'

const router = useRouter()
const calculations = ref<CommissionCalculationDto[]>([])
const loading = ref(false)
const status = ref<string | null>(null)
const page = ref(1)
const pageSize = ref(20)
const totalRecords = ref(0)

const statusOptions = [
  { label: 'All', value: null },
  { label: 'Pending', value: 'Pending' },
  { label: 'Approved', value: 'Approved' },
  { label: 'Rejected', value: 'Rejected' },
  { label: 'Settled', value: 'Settled' },
  { label: 'Voided', value: 'Voided' }
]

async function load() {
  loading.value = true
  try {
    const result = await commissionCalculationsApi.search(page.value, pageSize.value, status.value || undefined)
    calculations.value = result.items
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

function onRowClick(event: { data: CommissionCalculationDto }) {
  router.push(`/sales/commission-calculations/${event.data.id}`)
}

watch(status, () => {
  page.value = 1
  load()
})

onMounted(load)
</script>

<template>
  <div class="commission-calculation-list">
    <div class="commission-calculation-list__header">
      <h1>{{ t('commissionCalculation.listTitle') }}</h1>
    </div>

    <div class="commission-calculation-list__filters">
      <Select v-model="status" :options="statusOptions" optionLabel="label" optionValue="value" :placeholder="t('commissionCalculation.filterByStatus')" />
    </div>

    <DataTable
      :value="calculations"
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
      <Column field="salesOrderId" :header="t('commissionCalculation.salesOrderId')" />
      <Column field="salespersonId" :header="t('commissionCalculation.salespersonId')" />
      <Column field="orderTotal" :header="t('commissionCalculation.orderTotal')" />
      <Column field="computedAmount" :header="t('commissionCalculation.computedAmount')" />
      <Column field="status" :header="t('commissionCalculation.status')">
        <template #body="{ data }">
          <Tag :value="data.status" />
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.commission-calculation-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1rem;
}
.commission-calculation-list__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
}
</style>
