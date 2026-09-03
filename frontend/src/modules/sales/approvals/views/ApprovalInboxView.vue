<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import { approvalsApi } from '../api'
import type { PendingApprovalSummaryDto } from '../types'

/** Approval Inbox / Pending Approval List - see SearchPendingApprovalsQuery's doc comment for why this
 * is "everyone with Sales.Order.Approve", not filtered to the current user's specific role. */
const router = useRouter()
const items = ref<PendingApprovalSummaryDto[]>([])
const loading = ref(false)
const page = ref(1)
const pageSize = ref(20)
const totalRecords = ref(0)

async function load() {
  loading.value = true
  try {
    const result = await approvalsApi.searchPending(page.value, pageSize.value)
    items.value = result.items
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

function openDetail(row: PendingApprovalSummaryDto) {
  router.push(`/sales/orders/${row.salesOrderId}/approval`)
}

function onRowClick(event: { data: PendingApprovalSummaryDto }) {
  openDetail(event.data)
}

onMounted(load)
</script>

<template>
  <div class="approval-inbox">
    <h1>Approval Inbox</h1>

    <DataTable
      :value="items"
      :loading="loading"
      dataKey="salesOrderApprovalId"
      lazy
      paginator
      :rows="pageSize"
      :totalRecords="totalRecords"
      :first="(page - 1) * pageSize"
      @page="onPage"
      @row-click="onRowClick"
    >
      <Column field="salesOrderCode" header="Sales Order" />
      <Column field="totalAmount" header="Amount" />
      <Column field="currentLevel" header="Level" />
      <Column header="Awaiting">
        <template #body="{ data }">{{ data.currentLevelApproverRoles.join(', ') }}</template>
      </Column>
      <Column field="submittedAt" header="Submitted">
        <template #body="{ data }">{{ new Date(data.submittedAt).toLocaleString() }}</template>
      </Column>
    </DataTable>
  </div>
</template>
