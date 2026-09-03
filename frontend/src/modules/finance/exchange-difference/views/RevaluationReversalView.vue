<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import Button from 'primevue/button'
import Textarea from 'primevue/textarea'
import DatePicker from 'primevue/datepicker'
import { revaluationRunsApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import type { RevaluationRunDto } from '../types'

/**
 * Revaluation Reversal - reason + posting date, explicit confirmation
 * (docs/specifications/usecases/finance/ExchangeDifferenceManagement.md, Lifecycle #5). Requires
 * Finance.RevaluationRun.Reverse, separately permissioned from Submit deliberately (Permission Matrix).
 * Creates a new reversing Voucher; nothing is deleted and the original Run/Voucher are left intact.
 */

const route = useRoute()
const router = useRouter()
const auth = useAuthStore()
const id = route.params.id as string

const run = ref<RevaluationRunDto | null>(null)
const confirmed = ref(false)
const busy = ref(false)
const errorMessage = ref<string | null>(null)

function todayIso(): string {
  return new Date().toISOString().slice(0, 10)
}

const form = reactive({
  reversalReason: '',
  reversalPostingDateInput: new Date()
})

async function load() {
  run.value = await revaluationRunsApi.getById(id)
}

async function reverse() {
  if (!form.reversalReason.trim()) {
    errorMessage.value = 'A Reversal Reason is required.'
    return
  }
  if (!confirmed.value) {
    errorMessage.value = 'Confirm that you intend to reverse this Posted Revaluation Run.'
    return
  }
  busy.value = true
  errorMessage.value = null
  try {
    await revaluationRunsApi.reverse(id, {
      reversalReason: form.reversalReason,
      reversalPostingDate: form.reversalPostingDateInput ? form.reversalPostingDateInput.toISOString().slice(0, 10) : todayIso()
    })
    router.push({ name: 'finance-revaluation-run-detail', params: { id } })
  } catch {
    errorMessage.value = 'Failed to Reverse Revaluation Run. It must be Posted and its Fiscal Period must still be Open.'
  } finally {
    busy.value = false
  }
}

onMounted(load)
</script>

<template>
  <div v-if="run" class="revaluation-reversal">
    <h1>Reverse Revaluation Run {{ run.runNumber }}</h1>
    <p class="revaluation-reversal__hint">
      Reversal creates a new reversing Voucher - the original Voucher and every Revaluation Result row remain
      unchanged. The Fiscal Period becomes revaluable again once this completes.
    </p>

    <p v-if="errorMessage" class="revaluation-reversal__error">{{ errorMessage }}</p>

    <template v-if="run.status !== 'Posted'">
      <p class="revaluation-reversal__error">Only a Posted Revaluation Run can be reversed. This Run's status is {{ run.status }}.</p>
    </template>

    <template v-else-if="!auth.hasPermission('Finance.RevaluationRun.Reverse')">
      <p class="revaluation-reversal__error">You do not have permission to reverse a Revaluation Run.</p>
    </template>

    <template v-else>
      <div class="revaluation-reversal__field">
        <label for="reversalReason">Reversal Reason</label>
        <Textarea id="reversalReason" v-model="form.reversalReason" rows="4" maxlength="1000" />
      </div>

      <div class="revaluation-reversal__field">
        <label for="reversalPostingDate">Reversal Posting Date</label>
        <DatePicker id="reversalPostingDate" v-model="form.reversalPostingDateInput" showIcon />
      </div>

      <div class="revaluation-reversal__confirm">
        <input id="confirmReversal" v-model="confirmed" type="checkbox" />
        <label for="confirmReversal">
          I confirm I intend to reverse Posted Revaluation Run {{ run.runNumber }}. This creates a new reversing
          Voucher and cannot be undone.
        </label>
      </div>

      <div class="revaluation-reversal__actions">
        <Button label="Reverse" severity="danger" :loading="busy" :disabled="!confirmed" @click="reverse" />
        <Button label="Cancel" text @click="router.push({ name: 'finance-revaluation-run-detail', params: { id } })" />
      </div>
    </template>
  </div>
</template>

<style scoped>
.revaluation-reversal {
  max-width: 40rem;
}
.revaluation-reversal__hint {
  color: var(--p-text-muted-color, #6b7280);
  margin-bottom: 1rem;
}
.revaluation-reversal__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.revaluation-reversal__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
.revaluation-reversal__confirm {
  display: flex;
  align-items: flex-start;
  gap: 0.5rem;
  margin: 1rem 0;
}
.revaluation-reversal__actions {
  display: flex;
  gap: 0.5rem;
}
</style>
