<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import DatePicker from 'primevue/datepicker'
import { rfqsApi } from '../api'
import AttachmentPanel from '../../../core/attachments/components/AttachmentPanel.vue'
import type { RfqDto } from '../types'

const route = useRoute()
const router = useRouter()
const rfq = ref<RfqDto | null>(null)
const busy = ref(false)

const showInviteDialog = ref(false)
const inviteSupplierId = ref('')

const showReviseDialog = ref(false)
const newExpirationDate = ref(new Date(new Date().setDate(new Date().getDate() + 14)))

const id = route.params.id as string

async function load() {
  rfq.value = await rfqsApi.getById(id)
}

async function inviteSupplier() {
  if (!inviteSupplierId.value.trim()) return
  busy.value = true
  try {
    await rfqsApi.inviteSupplier(id, inviteSupplierId.value.trim())
    showInviteDialog.value = false
    inviteSupplierId.value = ''
    await load()
  } finally {
    busy.value = false
  }
}

async function removeSupplier(supplierId: string) {
  busy.value = true
  try {
    await rfqsApi.removeSupplier(id, supplierId)
    await load()
  } finally {
    busy.value = false
  }
}

async function send() {
  busy.value = true
  try {
    await rfqsApi.send(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function close() {
  busy.value = true
  try {
    await rfqsApi.close(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function cancel() {
  busy.value = true
  try {
    await rfqsApi.cancel(id)
    await load()
  } finally {
    busy.value = false
  }
}

async function revise() {
  busy.value = true
  try {
    const newId = await rfqsApi.revise(id, { newExpirationDate: newExpirationDate.value.toISOString().slice(0, 10) })
    showReviseDialog.value = false
    router.push(`/purchase/rfqs/${newId}`)
  } finally {
    busy.value = false
  }
}

onMounted(load)
</script>

<template>
  <div v-if="rfq" class="rfq-detail">
    <div class="rfq-detail__header">
      <h1>{{ rfq.code }}</h1>
      <Tag :value="rfq.status" />
    </div>

    <dl class="rfq-detail__meta">
      <dt>Expiration Date</dt>
      <dd>{{ rfq.expirationDate }}</dd>
      <dt>Remark</dt>
      <dd>{{ rfq.remark ?? '-' }}</dd>
      <dt>Source Purchase Requests</dt>
      <dd>{{ rfq.sourcePurchaseRequestIds.join(', ') }}</dd>
      <template v-if="rfq.previousRfqId">
        <dt>Revised From</dt>
        <dd>
          <router-link :to="`/purchase/rfqs/${rfq.previousRfqId}`">{{ rfq.previousRfqId }}</router-link>
        </dd>
      </template>
    </dl>

    <h2>Lines</h2>
    <DataTable :value="rfq.lines">
      <Column field="productId" header="Product" />
      <Column field="description" header="Description" />
      <Column field="quantity" header="Qty" />
      <Column field="warehouseId" header="Warehouse" />
    </DataTable>

    <h2>Invited Suppliers</h2>
    <DataTable :value="rfq.suppliers">
      <Column field="supplierId" header="Supplier" />
      <Column field="invitedAt" header="Invited At" />
      <Column header="">
        <template #body="{ data }">
          <Button
            v-if="rfq.status === 'Draft'"
            icon="pi pi-trash"
            severity="danger"
            text
            :loading="busy"
            @click="removeSupplier(data.supplierId)"
          />
        </template>
      </Column>
    </DataTable>
    <Button v-if="rfq.status === 'Draft'" label="Invite Supplier" icon="pi pi-plus" text @click="showInviteDialog = true" />

    <div class="rfq-detail__actions">
      <Button v-if="rfq.status === 'Draft'" label="Send" :loading="busy" @click="send" />
      <Button v-if="rfq.status === 'Sent'" label="Close" severity="success" :loading="busy" @click="close" />
      <Button
        v-if="['Draft', 'Sent'].includes(rfq.status)"
        label="Cancel"
        severity="secondary"
        text
        :loading="busy"
        @click="cancel"
      />
      <Button
        v-if="rfq.status !== 'Draft'"
        label="Revise"
        severity="secondary"
        :loading="busy"
        @click="showReviseDialog = true"
      />
    </div>

    <Dialog v-model:visible="showInviteDialog" header="Invite Supplier" modal>
      <InputText v-model="inviteSupplierId" placeholder="Supplier Id" />
      <template #footer>
        <Button label="Invite" :loading="busy" @click="inviteSupplier" />
      </template>
    </Dialog>

    <Dialog v-model:visible="showReviseDialog" header="Revise RFQ" modal>
      <label for="newExpirationDate">New Expiration Date</label>
      <DatePicker id="newExpirationDate" v-model="newExpirationDate" />
      <template #footer>
        <Button label="Create Revision" :loading="busy" @click="revise" />
      </template>
    </Dialog>

    <AttachmentPanel entity-type="Purchase.Rfq" :entity-id="id" />
  </div>
</template>

<style scoped>
.rfq-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.rfq-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.rfq-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin-top: 1rem;
}
</style>
