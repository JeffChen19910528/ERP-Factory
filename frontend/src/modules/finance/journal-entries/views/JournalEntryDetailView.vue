<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import DatePicker from 'primevue/datepicker'
import { journalEntriesApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import type { JournalEntryDto } from '../types'

const route = useRoute()
const router = useRouter()
const auth = useAuthStore()
const id = route.params.id as string

const journalEntry = ref<JournalEntryDto | null>(null)
const busy = ref(false)
const errorMessage = ref<string | null>(null)

const showReverseDialog = ref(false)
const reverseForm = reactive({ reversalPostingDateInput: new Date() })

async function load() {
  journalEntry.value = await journalEntriesApi.getById(id)
}

function todayIso(): string {
  return new Date().toISOString().slice(0, 10)
}

function toIsoDate(date: Date | null): string | null {
  return date ? date.toISOString().slice(0, 10) : null
}

async function post() {
  busy.value = true
  errorMessage.value = null
  try {
    await journalEntriesApi.post(id)
    await load()
  } catch {
    errorMessage.value = 'Failed to post Journal Entry. It must still be Draft and its Fiscal Period must still be Open.'
  } finally {
    busy.value = false
  }
}

function openReverseDialog() {
  reverseForm.reversalPostingDateInput = new Date()
  errorMessage.value = null
  showReverseDialog.value = true
}

async function reverse() {
  busy.value = true
  errorMessage.value = null
  try {
    const reversalId = await journalEntriesApi.reverse(id, {
      reversalPostingDate: toIsoDate(reverseForm.reversalPostingDateInput) ?? todayIso()
    })
    showReverseDialog.value = false
    router.push({ name: 'finance-journal-entry-detail', params: { id: reversalId } })
  } catch {
    errorMessage.value = 'Failed to reverse Journal Entry. It must be Posted.'
  } finally {
    busy.value = false
  }
}

function statusSeverity(status: string): 'success' | 'info' | 'secondary' {
  switch (status) {
    case 'Posted':
      return 'success'
    case 'Reversed':
      return 'secondary'
    default:
      return 'info'
  }
}

onMounted(load)
</script>

<template>
  <div v-if="journalEntry" class="journal-entry-detail">
    <div class="journal-entry-detail__header">
      <h1>Journal Entry</h1>
      <Tag :value="journalEntry.status" :severity="statusSeverity(journalEntry.status)" />
    </div>

    <p v-if="errorMessage" class="journal-entry-detail__error">{{ errorMessage }}</p>

    <dl class="journal-entry-detail__meta">
      <dt>Fiscal Period</dt>
      <dd>{{ journalEntry.fiscalPeriodId }}</dd>
      <dt>Posting Date</dt>
      <dd>{{ journalEntry.postingDate }}</dd>
      <dt>Description</dt>
      <dd>{{ journalEntry.description }}</dd>
      <dt>Journal Type</dt>
      <dd>{{ journalEntry.journalType }}</dd>
      <dt>Source Reference</dt>
      <dd>{{ journalEntry.sourceReferenceType ? `${journalEntry.sourceReferenceType} / ${journalEntry.sourceReferenceId}` : '-' }}</dd>
      <dt>Total Debit / Credit</dt>
      <dd>{{ journalEntry.totalDebit }} / {{ journalEntry.totalCredit }}</dd>
    </dl>

    <div class="journal-entry-detail__header-actions">
      <Button
        v-if="journalEntry.status === 'Draft' && auth.hasPermission('Finance.JournalEntry.Post')"
        label="Post"
        severity="success"
        :loading="busy"
        @click="post"
      />
      <Button
        v-if="journalEntry.status === 'Posted' && auth.hasPermission('Finance.JournalEntry.Reverse')"
        label="Reverse"
        severity="danger"
        text
        :loading="busy"
        @click="openReverseDialog"
      />
    </div>

    <h2>Lines</h2>
    <DataTable :value="journalEntry.lines" dataKey="id">
      <Column field="accountId" header="Account Id" />
      <Column field="debitAmount" header="Debit" />
      <Column field="creditAmount" header="Credit" />
      <Column header="Currency">
        <template #body="{ data }">{{ data.currencyId ?? '-' }}</template>
      </Column>
      <Column header="Description">
        <template #body="{ data }">{{ data.description ?? '-' }}</template>
      </Column>
    </DataTable>

    <Dialog v-model:visible="showReverseDialog" header="Reverse Journal Entry" modal :style="{ width: '26rem' }">
      <p class="journal-entry-detail__hint">
        Reversing creates a new, separate Posted Journal Entry with every Debit/Credit swapped. This entry
        itself becomes Reversed - its own Lines are never mutated.
      </p>
      <div class="journal-entry-detail__field">
        <label for="reversalPostingDate">Reversal Posting Date</label>
        <DatePicker id="reversalPostingDate" v-model="reverseForm.reversalPostingDateInput" showIcon />
      </div>

      <template #footer>
        <Button label="Cancel" text @click="showReverseDialog = false" />
        <Button label="Reverse" severity="danger" :loading="busy" @click="reverse" />
      </template>
    </Dialog>
  </div>
</template>

<style scoped>
.journal-entry-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.journal-entry-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.journal-entry-detail__error {
  color: var(--p-red-500, #e24c4c);
}
.journal-entry-detail__header-actions {
  display: flex;
  gap: 0.5rem;
  margin: 1rem 0;
}
.journal-entry-detail__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 24rem;
}
.journal-entry-detail__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
</style>
