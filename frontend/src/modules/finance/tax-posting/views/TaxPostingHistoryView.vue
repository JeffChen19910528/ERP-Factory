<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import InputText from 'primevue/inputtext'
import Select from 'primevue/select'
import { taxPostingsApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import { TAX_DIRECTIONS, TAX_POSTING_STATUSES, type TaxDirection, type TaxPostingDto, type TaxPostingStatus } from '../types'

/**
 * Tax Posting History - paged, filterable by status / direction / period / source document. This *is* the
 * audit trail (docs/specifications/usecases/finance/TaxPosting.md, Tax Posting History) - nothing here is ever
 * deleted, only Posted/Skipped/Reversed, so history is complete by construction.
 */

const router = useRouter()
const auth = useAuthStore()

const postings = ref<TaxPostingDto[]>([])
const loading = ref(false)

const filterStatus = ref<TaxPostingStatus | null>(null)
const filterDirection = ref<TaxDirection | null>(null)
const filterFiscalPeriodId = ref<string | null>(null)

async function load() {
  loading.value = true
  try {
    const result = await taxPostingsApi.search(1, 100, {
      status: filterStatus.value,
      direction: filterDirection.value,
      fiscalPeriodId: filterFiscalPeriodId.value
    })
    postings.value = result.items
  } finally {
    loading.value = false
  }
}

function statusSeverity(status: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
  switch (status) {
    case 'Posted':
      return 'success'
    case 'Draft':
      return 'warn'
    case 'Skipped':
      return 'secondary'
    case 'Reversed':
      return 'danger'
    default:
      return 'secondary'
  }
}

function openReverse(posting: TaxPostingDto) {
  router.push({ name: 'finance-tax-posting-reversal', params: { id: posting.id } })
}

onMounted(load)
</script>

<template>
  <div class="tax-posting-history">
    <div class="tax-posting-history__header">
      <h1>Tax Posting History</h1>
      <Button v-if="auth.hasPermission('Finance.TaxPosting.Preview')" label="Preview / Post" icon="pi pi-plus" @click="router.push({ name: 'finance-tax-posting-preview' })" />
    </div>

    <div class="tax-posting-history__filters">
      <Select v-model="filterStatus" :options="TAX_POSTING_STATUSES" placeholder="All Statuses" showClear @change="load" />
      <Select v-model="filterDirection" :options="TAX_DIRECTIONS" placeholder="All Directions" showClear @change="load" />
      <InputText v-model="filterFiscalPeriodId" placeholder="Fiscal Period Id" @change="load" />
    </div>

    <DataTable :value="postings" :loading="loading" dataKey="id">
      <Column field="postingNumber" header="Posting Number" />
      <Column field="direction" header="Direction" />
      <Column field="sourceReferenceType" header="Source" />
      <Column field="taxRate" header="Rate %" />
      <Column field="taxableAmount" header="Taxable Amount" />
      <Column field="taxAmount" header="Tax Amount" />
      <Column header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" :severity="statusSeverity(data.status)" />
        </template>
      </Column>
      <Column header="Actions">
        <template #body="{ data }">
          <Button
            v-if="auth.hasPermission('Finance.TaxPosting.Reverse') && data.status === 'Posted'" label="Reverse" size="small" text
            @click="openReverse(data)"
          />
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.tax-posting-history__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1rem;
}
.tax-posting-history__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
}
</style>
