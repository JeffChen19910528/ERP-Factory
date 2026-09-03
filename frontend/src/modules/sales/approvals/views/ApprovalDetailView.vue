<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import Timeline from 'primevue/timeline'
import { useAuthStore } from '../../../../stores/auth'
import { approvalsApi } from '../api'
import type { SalesOrderApprovalDto } from '../types'

const route = useRoute()
const router = useRouter()
const auth = useAuthStore()
const salesOrderId = route.params.id as string

const approval = ref<SalesOrderApprovalDto | null>(null)
const busy = ref(false)

const showRejectDialog = ref(false)
const rejectReason = ref('')
const showDelegateDialog = ref(false)
const delegateToApproverId = ref('')
const showOverrideDialog = ref(false)
const overrideApproved = ref(true)
const overrideReason = ref('')

async function load() {
  approval.value = await approvalsApi.getStatus(salesOrderId)
}

const actionableSteps = computed(() =>
  approval.value?.steps.filter(s => s.level === approval.value!.currentLevel && (s.status === 'Pending' || s.status === 'Delegated')) ?? []
)

/** null when there is exactly one actionable step (backend resolves it implicitly); otherwise the
 * caller (this UI) must pick which parallel step they are acting on. */
const selectedStepNumber = ref<number | null>(null)

async function approve() {
  busy.value = true
  try {
    await approvalsApi.approve(salesOrderId, selectedStepNumber.value)
    await load()
  } finally {
    busy.value = false
  }
}

async function reject() {
  busy.value = true
  try {
    await approvalsApi.reject(salesOrderId, selectedStepNumber.value, rejectReason.value)
    showRejectDialog.value = false
    await load()
  } finally {
    busy.value = false
  }
}

async function recall() {
  busy.value = true
  try {
    await approvalsApi.recall(salesOrderId)
    router.push(`/sales/orders/${salesOrderId}`)
  } finally {
    busy.value = false
  }
}

async function delegate() {
  busy.value = true
  try {
    await approvalsApi.delegate(salesOrderId, selectedStepNumber.value, delegateToApproverId.value)
    showDelegateDialog.value = false
    await load()
  } finally {
    busy.value = false
  }
}

async function override() {
  busy.value = true
  try {
    await approvalsApi.override(salesOrderId, overrideApproved.value, overrideReason.value)
    showOverrideDialog.value = false
    await load()
  } finally {
    busy.value = false
  }
}

onMounted(load)
</script>

<template>
  <div v-if="approval" class="approval-detail">
    <div class="approval-detail__header">
      <h1>Sales Order Approval</h1>
      <Tag :value="approval.status" />
      <span class="approval-detail__level">Level {{ approval.currentLevel }}</span>
    </div>

    <h2>Approval Steps</h2>
    <DataTable :value="approval.steps">
      <Column field="stepNumber" header="#" />
      <Column field="level" header="Level" />
      <Column field="approverRole" header="Approver Role" />
      <Column field="status" header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" />
        </template>
      </Column>
    </DataTable>

    <div v-if="approval.status === 'Pending'" class="approval-detail__step-picker">
      <label v-if="actionableSteps.length > 1">Acting on step:</label>
      <InputNumber v-if="actionableSteps.length > 1" v-model="selectedStepNumber" placeholder="Step #" />
    </div>

    <div class="approval-detail__actions">
      <template v-if="approval.status === 'Pending' && auth.hasPermission('Sales.Order.Approve')">
        <Button label="Approve" severity="success" :loading="busy" @click="approve" />
        <Button label="Reject" severity="danger" :loading="busy" @click="showRejectDialog = true" />
        <Button label="Delegate" text :loading="busy" @click="showDelegateDialog = true" />
        <Button label="Escalate" text :loading="busy" @click="approvalsApi.escalate(salesOrderId, selectedStepNumber).then(load)" />
      </template>
      <Button
        v-if="approval.status === 'Pending' && auth.hasPermission('Sales.Order.Submit')"
        label="Recall"
        severity="secondary"
        text
        :loading="busy"
        @click="recall"
      />
      <Button
        v-if="approval.status === 'Pending' && auth.hasPermission('Sales.Order.Override')"
        label="Override"
        severity="warning"
        text
        :loading="busy"
        @click="showOverrideDialog = true"
      />
    </div>

    <h2>Approval Timeline</h2>
    <Timeline :value="approval.history" layout="vertical">
      <template #content="{ item }">
        <strong>{{ item.decision }}</strong>
        <span v-if="item.stepNumber"> (step {{ item.stepNumber }})</span>
        <div>{{ item.reason }}</div>
        <small>{{ new Date(item.decidedAt).toLocaleString() }} - {{ item.previousStatus }} &rarr; {{ item.newStatus }}</small>
      </template>
    </Timeline>

    <Dialog v-model:visible="showRejectDialog" header="Reject" modal>
      <InputText v-model="rejectReason" placeholder="Reason" />
      <template #footer>
        <Button label="Reject" severity="danger" @click="reject" />
      </template>
    </Dialog>

    <Dialog v-model:visible="showDelegateDialog" header="Delegate" modal>
      <InputText v-model="delegateToApproverId" placeholder="Delegate to Approver Id" />
      <template #footer>
        <Button label="Delegate" @click="delegate" />
      </template>
    </Dialog>

    <Dialog v-model:visible="showOverrideDialog" header="Override Approval" modal>
      <div class="approval-detail__override-choice">
        <label><input v-model="overrideApproved" type="radio" :value="true" /> Approve</label>
        <label><input v-model="overrideApproved" type="radio" :value="false" /> Reject</label>
      </div>
      <InputText v-model="overrideReason" placeholder="Reason (required)" />
      <template #footer>
        <Button label="Confirm Override" severity="warning" @click="override" />
      </template>
    </Dialog>
  </div>
</template>

<style scoped>
.approval-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.approval-detail__level {
  color: var(--p-text-muted-color, #666);
}
.approval-detail__step-picker {
  display: flex;
  align-items: center;
  gap: 0.5rem;
  margin: 0.5rem 0;
}
.approval-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin: 1rem 0;
}
.approval-detail__override-choice {
  display: flex;
  gap: 1rem;
  margin-bottom: 0.75rem;
}
</style>
