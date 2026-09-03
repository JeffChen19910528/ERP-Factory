<script setup lang="ts">
import { onMounted, ref } from 'vue'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import ColumnGroup from 'primevue/columngroup'
import Row from 'primevue/row'
import DatePicker from 'primevue/datepicker'
import InputText from 'primevue/inputtext'
import Button from 'primevue/button'
import { accountsPayableApi } from '../api'
import type { VendorStatementDto } from '../types'

const supplierId = ref('')
const dateFromInput = ref(new Date(new Date().setMonth(new Date().getMonth() - 3)))
const dateToInput = ref(new Date())
const statement = ref<VendorStatementDto | null>(null)
const loading = ref(false)
const errorMessage = ref<string | null>(null)

function toIsoDate(date: Date | null): string {
  return date ? date.toISOString().slice(0, 10) : new Date().toISOString().slice(0, 10)
}

async function load() {
  if (!supplierId.value) return
  loading.value = true
  errorMessage.value = null
  try {
    statement.value = await accountsPayableApi.getVendorStatement(supplierId.value, toIsoDate(dateFromInput.value), toIsoDate(dateToInput.value))
  } catch {
    errorMessage.value = 'Failed to load the Vendor Statement.'
    statement.value = null
  } finally {
    loading.value = false
  }
}

onMounted(() => {
  if (supplierId.value) load()
})
</script>

<template>
  <div class="vendor-statement">
    <h1>Vendor Statement</h1>

    <p class="vendor-statement__hint">
      Every Approved Invoice/Note for one Supplier in chronological order plus a running balance.
    </p>

    <div class="vendor-statement__filters">
      <InputText v-model="supplierId" placeholder="Supplier Id" />
      <DatePicker v-model="dateFromInput" placeholder="Date From" showIcon />
      <DatePicker v-model="dateToInput" placeholder="Date To" showIcon />
      <Button label="Load" @click="load" />
    </div>

    <p v-if="errorMessage" class="vendor-statement__error">{{ errorMessage }}</p>

    <template v-if="statement">
      <DataTable :value="statement.rows" :loading="loading" dataKey="id">
        <Column field="date" header="Date" />
        <Column field="documentType" header="Type" />
        <Column field="documentNumber" header="Number" />
        <Column field="description" header="Description" />
        <Column field="amount" header="Amount" />
        <Column field="runningBalance" header="Running Balance" />

        <template #empty>No activity for this Supplier in the selected range.</template>

        <ColumnGroup type="footer">
          <Row>
            <Column footer="Closing Balance" footerStyle="text-align:right; font-weight:600" :colspan="5" />
            <Column :footer="statement.closingBalance.toFixed(2)" footerStyle="font-weight:600" />
          </Row>
        </ColumnGroup>
      </DataTable>
    </template>
    <p v-else class="vendor-statement__empty">Enter a Supplier Id and click Load.</p>
  </div>
</template>

<style scoped>
.vendor-statement__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 52rem;
  margin-bottom: 1rem;
}
.vendor-statement__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
  align-items: center;
}
.vendor-statement__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.vendor-statement__empty {
  color: var(--p-text-muted-color, #6b7280);
}
</style>
