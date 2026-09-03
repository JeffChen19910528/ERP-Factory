<script setup lang="ts">
import { onMounted, ref, watch } from 'vue'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import ColumnGroup from 'primevue/columngroup'
import Row from 'primevue/row'
import DatePicker from 'primevue/datepicker'
import { accountsReceivableApi } from '../api'
import type { AccountsReceivableAgingDto } from '../types'

const asOfDateInput = ref(new Date())
const aging = ref<AccountsReceivableAgingDto | null>(null)
const loading = ref(false)
const errorMessage = ref<string | null>(null)

function toIsoDate(date: Date | null): string {
  return date ? date.toISOString().slice(0, 10) : new Date().toISOString().slice(0, 10)
}

async function load() {
  loading.value = true
  errorMessage.value = null
  try {
    aging.value = await accountsReceivableApi.getAging(toIsoDate(asOfDateInput.value))
  } catch {
    errorMessage.value = 'Failed to load the Accounts Receivable Aging report.'
    aging.value = null
  } finally {
    loading.value = false
  }
}

watch(asOfDateInput, load)

onMounted(load)
</script>

<template>
  <div class="ar-aging">
    <h1>Accounts Receivable Aging</h1>

    <p class="ar-aging__hint">
      One row per Customer - buckets every Approved Invoice's own net outstanding (Total - Received -
      approved Credit Notes + approved Debit Notes) by Due Date vs the As Of date. Fully collected Invoices
      are excluded.
    </p>

    <div class="ar-aging__filters">
      <DatePicker v-model="asOfDateInput" showIcon />
    </div>

    <p v-if="errorMessage" class="ar-aging__error">{{ errorMessage }}</p>

    <DataTable :value="aging?.rows ?? []" :loading="loading" dataKey="customerId">
      <Column field="customerId" header="Customer" />
      <Column field="current" header="Current" />
      <Column field="days1To30" header="1-30 Days" />
      <Column field="days31To60" header="31-60 Days" />
      <Column field="days61To90" header="61-90 Days" />
      <Column field="days90Plus" header="90+ Days" />
      <Column field="total" header="Total" />

      <template #empty>No outstanding Customer Invoices as of this date.</template>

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
.ar-aging__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 52rem;
  margin-bottom: 1rem;
}
.ar-aging__filters {
  margin-bottom: 1rem;
  max-width: 16rem;
}
.ar-aging__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
</style>
