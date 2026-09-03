<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import Select from 'primevue/select'
import { useAuthStore } from '../../../../../stores/auth'
import { rfDevicesApi } from '../api'
import { RF_DEVICE_TYPES, type RegisterDeviceRequest, type RfDeviceDto, type RfDeviceType } from '../types'

const auth = useAuthStore()
const devices = ref<RfDeviceDto[]>([])
const loading = ref(false)
const errorMessage = ref<string | null>(null)

const showRegisterDialog = ref(false)
const saving = ref(false)

const form = reactive<RegisterDeviceRequest>({
  deviceCode: '',
  deviceType: 'Handheld' as RfDeviceType,
  serialNumber: '',
  remark: ''
})

const showAssignDialogForId = ref<string | null>(null)
const assignUserId = ref('')
const assignWarehouseId = ref('')

function resetForm() {
  form.deviceCode = ''
  form.deviceType = 'Handheld'
  form.serialNumber = ''
  form.remark = ''
}

async function load() {
  loading.value = true
  try {
    const result = await rfDevicesApi.search()
    devices.value = result.items
  } finally {
    loading.value = false
  }
}

function openRegisterDialog() {
  resetForm()
  errorMessage.value = null
  showRegisterDialog.value = true
}

async function save() {
  saving.value = true
  errorMessage.value = null
  try {
    await rfDevicesApi.register({
      ...form,
      serialNumber: form.serialNumber || null,
      remark: form.remark || null
    })
    showRegisterDialog.value = false
    await load()
  } catch {
    errorMessage.value = 'Failed to register Device. Device Code must be unique within this Company.'
  } finally {
    saving.value = false
  }
}

async function withAction(action: () => Promise<void>) {
  try {
    await action()
    await load()
  } catch {
    errorMessage.value = 'Action failed - the Device may have changed since it was loaded.'
  }
}

const activate = (id: string) => withAction(() => rfDevicesApi.activate(id))
const deactivate = (id: string) => withAction(() => rfDevicesApi.deactivate(id))

async function retire(id: string) {
  if (!confirm('Retire this Device? This is terminal - a Retired Device can no longer change Status or be assigned.')) {
    return
  }
  await withAction(() => rfDevicesApi.retire(id))
}

function openAssignDialog(id: string) {
  assignUserId.value = ''
  assignWarehouseId.value = ''
  showAssignDialogForId.value = id
}

async function saveAssignment() {
  if (!showAssignDialogForId.value) return
  await withAction(() =>
    rfDevicesApi.assign(showAssignDialogForId.value as string, {
      userId: assignUserId.value || null,
      warehouseId: assignWarehouseId.value || null
    })
  )
  showAssignDialogForId.value = null
}

const unassign = (id: string) => withAction(() => rfDevicesApi.unassign(id))

function statusSeverity(status: string): 'success' | 'warn' | 'danger' | 'secondary' {
  switch (status) {
    case 'Active':
      return 'success'
    case 'Retired':
      return 'danger'
    case 'Inactive':
      return 'secondary'
    default:
      return 'warn'
  }
}

onMounted(load)
</script>

<template>
  <div class="rf-device-list">
    <div class="rf-device-list__header">
      <h1>RF Devices</h1>
      <Button
        v-if="auth.hasPermission('RfDevice.Device.Register')"
        label="Register Device"
        icon="pi pi-plus"
        @click="openRegisterDialog"
      />
    </div>

    <p class="rf-device-list__hint">
      Device management only - Session/Login and Scan Command intake are the RF handheld client's own
      integration surface, not managed from this screen. RF Device is a Platform capability: it owns no
      business data and never updates Inventory directly.
    </p>

    <p v-if="errorMessage" class="rf-device-list__error">{{ errorMessage }}</p>

    <DataTable :value="devices" :loading="loading" dataKey="id">
      <Column field="deviceCode" header="Device Code" />
      <Column field="deviceType" header="Type" />
      <Column header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" :severity="statusSeverity(data.status)" />
        </template>
      </Column>
      <Column field="serialNumber" header="Serial Number">
        <template #body="{ data }">{{ data.serialNumber ?? '-' }}</template>
      </Column>
      <Column header="Assigned To">
        <template #body="{ data }">
          <span v-if="data.assignedToUserId || data.assignedToWarehouseId">
            {{ data.assignedToUserId ? `User: ${data.assignedToUserId}` : '' }}
            {{ data.assignedToWarehouseId ? `Warehouse: ${data.assignedToWarehouseId}` : '' }}
          </span>
          <span v-else>-</span>
        </template>
      </Column>
      <Column header="Actions">
        <template #body="{ data }">
          <div class="rf-device-list__actions">
            <Button
              v-if="auth.hasPermission('RfDevice.Device.ChangeStatus') && data.status !== 'Active' && data.status !== 'Retired'"
              label="Activate" size="small" text @click="activate(data.id)"
            />
            <Button
              v-if="auth.hasPermission('RfDevice.Device.ChangeStatus') && data.status !== 'Inactive' && data.status !== 'Retired'"
              label="Deactivate" size="small" text severity="secondary" @click="deactivate(data.id)"
            />
            <Button
              v-if="auth.hasPermission('RfDevice.Device.Assign') && data.status !== 'Retired'"
              label="Assign" size="small" text @click="openAssignDialog(data.id)"
            />
            <Button
              v-if="auth.hasPermission('RfDevice.Device.Unassign') && (data.assignedToUserId || data.assignedToWarehouseId)"
              label="Unassign" size="small" text severity="secondary" @click="unassign(data.id)"
            />
            <Button
              v-if="auth.hasPermission('RfDevice.Device.ChangeStatus') && data.status !== 'Retired'"
              label="Retire" size="small" text severity="danger" @click="retire(data.id)"
            />
          </div>
        </template>
      </Column>
    </DataTable>

    <Dialog v-model:visible="showRegisterDialog" header="Register Device" modal :style="{ width: '28rem' }">
      <div class="rf-device-list__field">
        <label for="deviceCode">Device Code</label>
        <InputText id="deviceCode" v-model="form.deviceCode" />
      </div>
      <div class="rf-device-list__field">
        <label for="deviceType">Device Type</label>
        <Select id="deviceType" v-model="form.deviceType" :options="RF_DEVICE_TYPES" />
      </div>
      <div class="rf-device-list__field">
        <label for="serialNumber">Serial Number (optional)</label>
        <InputText id="serialNumber" v-model="form.serialNumber" />
      </div>
      <div class="rf-device-list__field">
        <label for="remark">Remark</label>
        <InputText id="remark" v-model="form.remark" />
      </div>

      <template #footer>
        <Button label="Cancel" text @click="showRegisterDialog = false" />
        <Button label="Save" :loading="saving" @click="save" />
      </template>
    </Dialog>

    <Dialog :visible="!!showAssignDialogForId" header="Assign Device" modal :style="{ width: '26rem' }" @update:visible="(v) => !v && (showAssignDialogForId = null)">
      <div class="rf-device-list__field">
        <label for="assignUserId">User Id (optional)</label>
        <InputText id="assignUserId" v-model="assignUserId" />
      </div>
      <div class="rf-device-list__field">
        <label for="assignWarehouseId">Warehouse Id (optional)</label>
        <InputText id="assignWarehouseId" v-model="assignWarehouseId" />
      </div>

      <template #footer>
        <Button label="Cancel" text @click="showAssignDialogForId = null" />
        <Button label="Save" @click="saveAssignment" />
      </template>
    </Dialog>
  </div>
</template>

<style scoped>
.rf-device-list__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.5rem;
}
.rf-device-list__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1rem;
}
.rf-device-list__error {
  color: var(--p-red-500, #e24c4c);
  margin-bottom: 0.75rem;
}
.rf-device-list__actions {
  display: flex;
  gap: 0.25rem;
  flex-wrap: wrap;
}
.rf-device-list__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
</style>
