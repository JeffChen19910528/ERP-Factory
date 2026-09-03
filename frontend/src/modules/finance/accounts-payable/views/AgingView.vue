<script setup lang="ts">
import { onMounted, ref, watch } from 'vue'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import ColumnGroup from 'primevue/columngroup'
import Row from 'primevue/row'
import DatePicker from 'primevue/datepicker'
import { accountsPayableApi } from '../api'
import type { AccountsPayableAgingDto } from '../types'

const asOfDateInput = ref(new Date())
const aging = ref<AccountsPayableAgingDto | null>(null)
const loading = ref(false)
const errorMessage = ref<string | null>(null)

function toIsoDate(date: Date | null): string {
  return date ? date.toISOString().slice(0, 10) : new Date().toISOString().slice(0, 10)
}

async function load() {
  loading.value = true
  errorMessage.value = null
  try {
    aging.value = await accountsPayableApi.getAging(toIsoDate(asOfDateInput.value))
  } catch {
    errorMessage.value = 'Failed to load the Accounts Payable Aging report.'
    aging.value = null
  } finally {
    loading.value = false
  }
}

watch(asOfDateInput, load)

onMounted(load)
</script>

<template>
  <div class="ap-aging">
    <h1>Accounts Payable Aging</h1>

    <p class="ap-aging__hint">
      One row per Supplier - buckets every Approved Invoice's own net outstanding (Total - Paid - approved
      Credit Notes + approved Debit Notes) by Due Date vs the As Of date. Fully paid Invoices are excluded.
    </p>

    <div class="ap-aging__filters">
      <DatePicker v-model="asOfDateInput" showIcon />
    </div>

    <p v-if="errorMessage" class="ap-aging__error">{{ errorMessage }}</p>

    <DataTable :value="aging?.rows ?? []" :loading="loading" dataKey="supplierId">
      <Column field="supplierId" header="Supplier" />
      <Column field="current" header="Current" />
      <Column field="days1To30" header="1-30 Days" />
      <Column field="days31To60" header="31-60 Days" />
      <Column field="days61To90" header="61-90 Days" />
      <Column field="days90Plus" header="90+ Days" />
      <Column field="total" header="Total" />

      <template #empty>No outstanding Supplier Invoices as of this date.</template>

      <ColumnGroup v-if="aging" type="footer">
        <Row>
          <Column footer="Total" footerStyle="text-align:right; font-weight:600" :colspan="6" />
          <Column :footer="aging.total.toFixed(2)" footerStyle="font-weight:600" />
        </Row>
      </ColumnGroup>
    </DataTable>
  </div>
</template>

<style scoped>
.ap-aging__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 52rem;
  margin-bottom: 1rem;
}
.ap-aging__filters {
  margin-bottom: 1rem;
  max-width: 16rem;
}
.ap-aging__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
</style>
