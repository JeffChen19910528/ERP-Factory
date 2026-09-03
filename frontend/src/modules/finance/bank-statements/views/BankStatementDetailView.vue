<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Tag from 'primevue/tag'
import { bankStatementsApi } from '../api'
import AttachmentPanel from '../../../core/attachments/components/AttachmentPanel.vue'
import type { BankStatementDto, BankStatementLineMatchStatus } from '../types'

const route = useRoute()
const id = route.params.id as string

const statement = ref<BankStatementDto | null>(null)

async function load() {
  statement.value = await bankStatementsApi.getById(id)
}

function matchStatusSeverity(status: BankStatementLineMatchStatus): 'success' | 'info' | 'warn' | 'secondary' {
  switch (status) {
    case 'Matched':
      return 'success'
    case 'Adjusted':
      return 'info'
    default:
      return 'warn'
  }
}

onMounted(load)
</script>

<template>
  <div v-if="statement" class="bank-statement-detail">
    <div class="bank-statement-detail__header">
      <h1>Bank Statement - {{ statement.importedFileName }}</h1>
      <Tag :value="statement.status" severity="info" />
    </div>

    <dl class="bank-statement-detail__meta">
      <dt>Bank Account</dt>
      <dd>{{ statement.bankAccountId }}</dd>
      <dt>Statement Date</dt>
      <dd>{{ statement.statementDate }}</dd>
      <dt>Period</dt>
      <dd>{{ statement.periodStartDate }} - {{ statement.periodEndDate }}</dd>
      <dt>Opening Balance</dt>
      <dd>{{ statement.openingBalance }}</dd>
      <dt>Closing Balance</dt>
      <dd>{{ statement.closingBalance }}</dd>
    </dl>

    <h2>Statement Lines</h2>
    <DataTable :value="statement.lines" dataKey="id">
      <Column field="lineDate" header="Date" />
      <Column field="description" header="Description" />
      <Column field="amount" header="Amount" />
      <Column field="externalReference" header="Reference">
        <template #body="{ data }">{{ data.externalReference ?? '-' }}</template>
      </Column>
      <Column header="Match Status">
        <template #body="{ data }">
          <Tag :value="data.matchStatus" :severity="matchStatusSeverity(data.matchStatus)" />
        </template>
      </Column>
      <Column field="matchedBankTransactionId" header="Matched Bank Transaction">
        <template #body="{ data }">{{ data.matchedBankTransactionId ?? '-' }}</template>
      </Column>
    </DataTable>

    <AttachmentPanel entity-type="Finance.BankStatement" :entity-id="id" />
  </div>
</template>

<style scoped>
.bank-statement-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.bank-statement-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
</style>
