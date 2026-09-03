<script setup lang="ts">
import { onMounted, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import InputText from 'primevue/inputtext'
import { useAuthStore } from '../../../../stores/auth'
import { t } from '../../../../i18n/en'
import { salesReturnsApi } from '../api'
import type { SalesReturnDto } from '../types'

const router = useRouter()
const auth = useAuthStore()
const returns = ref<SalesReturnDto[]>([])
const loading = ref(false)
const keyword = ref('')
const page = ref(1)
const pageSize = ref(20)
const totalRecords = ref(0)

async function load() {
  loading.value = true
  try {
    const result = await salesReturnsApi.search(page.value, pageSize.value, keyword.value || undefined)
    returns.value = result.items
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

function onRowClick(event: { data: SalesReturnDto }) {
  router.push(`/sales/returns/${event.data.id}`)
}

watch(keyword, () => {
  page.value = 1
  load()
})

onMounted(load)
</script>

<template>
  <div class="sales-return-list">
    <div class="sales-return-list__header">
      <h1>{{ t('salesReturn.listTitle') }}</h1>
      <Button
        v-if="auth.hasPermission('Sales.Return.Create')"
        :label="t('salesReturn.newReturn')"
        icon="pi pi-plus"
        @click="router.push('/sales/returns/new')"
      />
    </div>

    <div class="sales-return-list__filters">
      <InputText v-model="keyword" placeholder="Search" />
    </div>

    <DataTable
      :value="returns"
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
      <Column field="code" :header="t('salesReturn.code')" />
      <Column field="returnDate" :header="t('salesReturn.returnDate')" />
      <Column field="totalAmount" :header="t('salesReturn.totalAmount')" />
      <Column field="status" :header="t('salesReturn.status')">
        <template #body="{ data }">
          <Tag :value="data.status" />
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.sales-return-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1rem;
}
.sales-return-list__filters {
  display: flex;
  gap: 0.75rem;
  margin-bottom: 1rem;
}
</style>
