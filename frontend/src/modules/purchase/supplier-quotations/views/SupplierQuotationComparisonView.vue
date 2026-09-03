<script setup lang="ts">
import { onMounted, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import InputNumber from 'primevue/inputnumber'
import Tag from 'primevue/tag'
import { supplierQuotationsApi } from '../api'
import type { SupplierQuotationComparisonResultDto } from '../types'

const route = useRoute()
const rfqId = route.params.rfqId as string

const result = ref<SupplierQuotationComparisonResultDto | null>(null)
const loading = ref(false)
const priceWeight = ref(0.5)
const deliveryLeadTimeWeight = ref(0.5)

async function load() {
  loading.value = true
  try {
    result.value = await supplierQuotationsApi.compare(rfqId, priceWeight.value, deliveryLeadTimeWeight.value)
  } finally {
    loading.value = false
  }
}

watch([priceWeight, deliveryLeadTimeWeight], load)
onMounted(load)
</script>

<template>
  <div class="supplier-quotation-comparison">
    <h1>Supplier Quotation Comparison</h1>
    <p class="supplier-quotation-comparison__hint">
      RFQ: <router-link :to="`/purchase/rfqs/${rfqId}`">{{ rfqId }}</router-link> - the recommendation below
      is a computed suggestion only; Accept/Reject remains a Purchase Officer decision made through each
      Supplier Quotation's own Workflow-mediated review.
    </p>

    <div class="supplier-quotation-comparison__weights">
      <div>
        <label for="priceWeight">Price Weight</label>
        <InputNumber id="priceWeight" v-model="priceWeight" :min="0" :max="1" :step="0.1" :minFractionDigits="1" />
      </div>
      <div>
        <label for="leadTimeWeight">Delivery Lead Time Weight</label>
        <InputNumber id="leadTimeWeight" v-model="deliveryLeadTimeWeight" :min="0" :max="1" :step="0.1" :minFractionDigits="1" />
      </div>
    </div>

    <DataTable :value="result?.items ?? []" :loading="loading" dataKey="supplierQuotationId">
      <Column field="code" header="Code" />
      <Column field="supplierId" header="Supplier" />
      <Column field="totalPrice" header="Total Price" />
      <Column field="deliveryLeadTimeDays" header="Lead Time (days)" />
      <Column field="score" header="Score">
        <template #body="{ data }">{{ data.score.toFixed(1) }}</template>
      </Column>
      <Column field="status" header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" />
        </template>
      </Column>
      <Column header="Recommended">
        <template #body="{ data }">
          <Tag v-if="data.isRecommended" value="Recommended" severity="success" />
        </template>
      </Column>
    </DataTable>

    <p v-if="result && result.items.length > 0 && !result.recommendedSupplierQuotationId" class="supplier-quotation-comparison__no-recommendation">
      No Recommended Supplier - every quotation in this comparison is Expired.
    </p>
  </div>
</template>

<style scoped>
.supplier-quotation-comparison__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1rem;
}
.supplier-quotation-comparison__weights {
  display: flex;
  gap: 1.5rem;
  margin-bottom: 1rem;
}
.supplier-quotation-comparison__weights label {
  display: block;
  margin-bottom: 0.25rem;
}
.supplier-quotation-comparison__no-recommendation {
  color: var(--p-text-muted-color, #6b7280);
  margin-top: 1rem;
}
</style>
