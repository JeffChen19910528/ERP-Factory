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
import { customerPricesApi } from '../api'
import type { CustomerPriceDto } from '../types'

const router = useRouter()
const auth = useAuthStore()
const customerPrices = ref<CustomerPriceDto[]>([])
const loading = ref(false)
const keyword = ref('')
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
    const result = await customerPricesApi.search(page.value, pageSize.value, keyword.value || undefined, status.value || undefined)
    customerPrices.value = result.items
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

function onRowClick(event: { data: CustomerPriceDto }) {
  router.push(`/sales/customer-prices/${event.data.id}`)
}

watch([keyword, status], () => {
  page.value = 1
  load()
})

onMounted(load)
</script>

<template>
  <div class="customer-price-list">
    <div class="customer-price-list__header">
      <h1>{{ t('customerPricing.listTitle') }}</h1>
      <Button
        v-if="auth.hasPermission('Sales.CustomerPricing.Create')"
        :label="t('customerPricing.newCustomerPrice')"
        icon="pi pi-plus"
        @click="router.push('/sales/customer-prices/new')"
      />
    </div>

    <div class="customer-price-list__filters">
      <InputText v-model="keyword" placeholder="Search" />
      <Select v-model="status" :options="statusOptions" optionLabel="label" optionValue="value" :placeholder="t('customerPricing.filterByStatus')" />
    </div>

    <DataTable
      :value="customerPrices"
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
      <Column field="customerId" :header="t('customerPricing.customer')" />
      <Column field="productId" :header="t('customerPricing.product')" />
      <Column field="currencyId" :header="t('customerPricing.currency')" />
      <Column field="pricingType" :header="t('customerPricing.pricingType')" />
      <Column field="minQuantity" :header="t('customerPricing.minQuantity')" />
      <Column field="priority" :header="t('customerPricing.priority')" />
      <Column field="status" :header="t('customerPricing.status')">
        <template #body="{ data }">
          <Tag :value="data.status" />
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.customer-price-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1rem;
}
.customer-price-list__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
}
</style>
