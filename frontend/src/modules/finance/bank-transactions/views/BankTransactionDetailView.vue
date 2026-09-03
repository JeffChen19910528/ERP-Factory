<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import DatePicker from 'primevue/datepicker'
import InputText from 'primevue/inputtext'
import { bankTransactionsApi } from '../api'
import { workflowApi } from '../../../../api/workflow'
import AttachmentPanel from '../../../core/attachments/components/AttachmentPanel.vue'
import { useAuthStore } from '../../../../stores/auth'
import type { BankTransactionDto } from '../types'

const route = useRoute()
const router = useRouter()
const auth = useAuthStore()
const id = route.params.id as string

const transaction = ref<BankTransactionDto | null>(null)
const busy = ref(false)
const errorMessage = ref<string | null>(null)

const showReverseDialog = ref(false)
const reverseForm = reactive({ reversalTransactionDateInput: new Date() })

const showRejectDialog = ref(false)
const rejectReason = ref('')

async function load() {
  transaction.value = await bankTransactionsApi.getById(id)
}

function todayIso(): string {
  return new Date().toISOString().slice(0, 10)
}

function toIsoDate(date: Date | null): string {
  return date ? date.toISOString().slice(0, 10) : todayIso()
}

async function submit() {
  busy.value = true
  errorMessage.value = null
  try {
    await bankTransactionsApi.submit(id)
    await load()
  } catch {
    errorMessage.value = 'Failed to submit Bank Transaction. It must still be Draft.'
  } finally {
    busy.value = false
  }
}

async function approve() {
  if (!transaction.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.approve(transaction.value.workflowInstanceId)
    await load()
  } finally {
    busy.value = false
  }
}

async function reject() {
  if (!transaction.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.reject(transaction.value.workflowInstanceId, rejectReason.value)
    showRejectDialog.value = false
    await load()
  } finally {
    busy.value = false
  }
}

async function reverse() {
  busy.value = true
  errorMessage.value = null
  try {
    const reversalId = await bankTransactionsApi.reverse(id, {
      reversalTransactionDate: toIsoDate(reverseForm.reversalTransactionDateInput)
    })
    showReverseDialog.value = false
    router.push({ name: 'finance-bank-transaction-detail', params: { id: reversalId } })
  } catch {
    errorMessage.value = 'Failed to reverse Bank Transaction. It must be Posted.'
  } finally {
    busy.value = false
  }
}

function statusSeverity(status: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
  switch (status) {
    case 'Posted':
      return 'success'
    case 'PendingApproval':
      return 'warn'
    case 'Rejected':
      return 'danger'
    case 'Reversed':
      return 'secondary'
    default:
      return 'info'
  }
}

onMounted(load)
</script>

<template>
  <div v-if="transaction" class="bank-transaction-detail">
    <div class="bank-transaction-detail__header">
      <h1>{{ transaction.transactionNumber }}</h1>
      <Tag :value="transaction.status" :severity="statusSeverity(transaction.status)" />
    </div>

    <p v-if="errorMessage" class="bank-transaction-detail__error">{{ errorMessage }}</p>

    <dl class="bank-transaction-detail__meta">
      <dt>Type</dt>
      <dd>{{ transaction.transactionType }}</dd>
      <dt>Bank Account</dt>
      <dd>{{ transaction.bankAccountId }}</dd>
      <dt>Counterpart Account</dt>
      <dd>{{ transaction.counterpartAccountId }}</dd>
      <dt>Counterpart Bank Account</dt>
      <dd>{{ transaction.counterpartBankAccountId ?? '-' }}</dd>
      <dt>Amount</dt>
      <dd>{{ transaction.amount }}</dd>
      <dt>Signed Amount</dt>
      <dd>{{ transaction.signedAmount }}</dd>
      <dt>Transaction Date</dt>
      <dd>{{ transaction.transactionDate }}</dd>
      <dt>Fiscal Period</dt>
      <dd>{{ transaction.fiscalPeriodId }}</dd>
      <dt>Description</dt>
      <dd>{{ transaction.description }}</dd>
      <dt>Source Reference</dt>
      <dd>{{ transaction.sourceReferenceType ? `${transaction.sourceReferenceType} / ${transaction.sourceReferenceId}` : '-' }}</dd>
      <dt>Bank Statement Line</dt>
      <dd>{{ transaction.bankStatementLineId ?? '-' }}</dd>
      <dt>Voucher</dt>
      <dd>
        <router-link v-if="transaction.voucherId" :to="`/finance/vouchers/${transaction.voucherId}`">{{ transaction.voucherId }}</router-link>
        <span v-else>-</span>
      </dd>
      <template v-if="transaction.rejectionReason">
        <dt>Rejection Reason</dt>
        <dd>{{ transaction.rejectionReason }}</dd>
      </template>
    </dl>

    <div class="bank-transaction-detail__actions">
      <Button
        v-if="transaction.status === 'Draft' && auth.hasPermission('Finance.BankTransaction.Submit')"
        label="Submit for Approval" :loading="busy" @click="submit"
      />
      <template v-if="transaction.status === 'PendingApproval' && transaction.workflowInstanceId">
        <Button label="Approve" severity="success" :loading="busy" @click="approve" />
        <Button label="Reject" severity="danger" :loading="busy" @click="showRejectDialog = true" />
      </template>
      <Button
        v-if="transaction.status === 'Posted' && auth.hasPermission('Finance.BankTransaction.Reverse')"
        label="Reverse" severity="danger" text :loading="busy" @click="showReverseDialog = true"
      />
    </div>

    <Dialog v-model:visible="showRejectDialog" header="Reject Bank Transaction" modal :style="{ width: '26rem' }">
      <InputText v-model="rejectReason" placeholder="Reason" />
      <template #footer>
        <Button label="Cancel" text @click="showRejectDialog = false" />
        <Button label="Reject" severity="danger" :loading="busy" @click="reject" />
      </template>
    </Dialog>

    <Dialog v-model:visible="showReverseDialog" header="Reverse Bank Transaction" modal :style="{ width: '26rem' }">
      <p class="bank-transaction-detail__hint">
        Reversing creates a new, separate Posted Bank Transaction (and its own reversing Voucher) with the
        opposite direction. This Transaction itself becomes Reversed. A Bank Transfer's linked pair is
        reversed together in one call.
      </p>
      <div class="bank-transaction-detail__field">
        <label for="reversalTransactionDate">Reversal Transaction Date</label>
        <DatePicker id="reversalTransactionDate" v-model="reverseForm.reversalTransactionDateInput" showIcon />
      </div>

      <template #footer>
        <Button label="Cancel" text @click="showReverseDialog = false" />
        <Button label="Reverse" severity="danger" :loading="busy" @click="reverse" />
      </template>
    </Dialog>

    <AttachmentPanel entity-type="Finance.BankTransaction" :entity-id="id" />
  </div>
</template>

<style scoped>
.bank-transaction-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.bank-transaction-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.bank-transaction-detail__error {
  color: var(--p-red-500, #e24c4c);
}
.bank-transaction-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin: 1rem 0;
  flex-wrap: wrap;
}
.bank-transaction-detail__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 24rem;
}
.bank-transaction-detail__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
</style>
