<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { useRoute } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import Select from 'primevue/select'
import DatePicker from 'primevue/datepicker'
import { fixedAssetsApi } from '../api'
import { fiscalYearsApi } from '../../fiscal-years/api'
import { accountsApi } from '../../accounts/api'
import { depreciationSchedulesApi } from '../../depreciation/api'
import AttachmentPanel from '../../../core/attachments/components/AttachmentPanel.vue'
import { useAuthStore } from '../../../../stores/auth'
import {
  DISPOSAL_KINDS,
  type AcquireFixedAssetRequest,
  type DisposalKind,
  type FixedAssetDto,
  type FixedAssetHistoryDto
} from '../types'
import type { FiscalYearDto } from '../../fiscal-years/types'
import type { AccountDto } from '../../accounts/types'
import type { DepreciationScheduleDto } from '../../depreciation/types'

const route = useRoute()
const auth = useAuthStore()
const id = route.params.id as string

const asset = ref<FixedAssetDto | null>(null)
const history = ref<FixedAssetHistoryDto | null>(null)
const fiscalYears = ref<FiscalYearDto[]>([])
const accounts = ref<AccountDto[]>([])
const busy = ref(false)
const errorMessage = ref<string | null>(null)

function todayIso(): string {
  return new Date().toISOString().slice(0, 10)
}

function toIsoDate(date: Date | null): string {
  return date ? date.toISOString().slice(0, 10) : todayIso()
}

const periodOptions = computed(() =>
  fiscalYears.value.flatMap((year) =>
    year.periods
      .filter((p) => p.status === 'Open')
      .map((p) => ({ label: `${year.code} - P${p.periodNumber} (${p.startDate} to ${p.endDate})`, value: p.id }))
  )
)

const accountOptions = computed(() => accounts.value.map((a) => ({ label: `${a.accountCode} - ${a.accountName}`, value: a.id })))

async function load() {
  asset.value = await fixedAssetsApi.getById(id)
}

async function loadHistory() {
  history.value = await fixedAssetsApi.getHistory(id)
}

async function loadFiscalYears() {
  const result = await fiscalYearsApi.search(1, 100)
  fiscalYears.value = result.items
}

async function loadAccounts() {
  const result = await accountsApi.search(1, 500, { status: 'Active' })
  accounts.value = result.items.filter((a) => a.isPostingAllowed)
}

// --- Depreciation Schedule summary (docs/specifications/usecases/finance/DepreciationManagement.md) ---
const depreciationSchedule = ref<DepreciationScheduleDto | null>(null)

async function loadDepreciationSchedule() {
  const result = await depreciationSchedulesApi.search(1, 1, { fixedAssetId: id, status: 'Active' })
  depreciationSchedule.value = result.items[0] ?? null
}

async function refreshAll() {
  await Promise.all([load(), loadHistory(), loadDepreciationSchedule()])
}

// --- Acquire ---
const showAcquireDialog = ref(false)
const acquireForm = reactive({
  acquisitionDateInput: new Date(),
  acquisitionCost: null as number | null,
  supplierId: '',
  supplierInvoiceId: '',
  currencyId: ''
})

function openAcquireDialog() {
  acquireForm.acquisitionDateInput = new Date()
  acquireForm.acquisitionCost = null
  acquireForm.supplierId = ''
  acquireForm.supplierInvoiceId = ''
  acquireForm.currencyId = ''
  errorMessage.value = null
  showAcquireDialog.value = true
}

async function acquire() {
  busy.value = true
  errorMessage.value = null
  try {
    const request: AcquireFixedAssetRequest = {
      acquisitionDate: toIsoDate(acquireForm.acquisitionDateInput),
      acquisitionCost: acquireForm.acquisitionCost ?? 0,
      supplierId: acquireForm.supplierId || null,
      supplierInvoiceId: acquireForm.supplierInvoiceId || null,
      currencyId: acquireForm.currencyId
    }
    await fixedAssetsApi.acquire(id, request)
    showAcquireDialog.value = false
    await refreshAll()
  } catch {
    errorMessage.value = 'Failed to Acquire Fixed Asset. It must still be Draft, and the Acquisition Cost must be positive.'
  } finally {
    busy.value = false
  }
}

// --- Add Additional Cost ---
const showAdditionalCostDialog = ref(false)
const additionalCostAmount = ref<number | null>(null)

function openAdditionalCostDialog() {
  additionalCostAmount.value = null
  errorMessage.value = null
  showAdditionalCostDialog.value = true
}

async function addAdditionalCost() {
  busy.value = true
  errorMessage.value = null
  try {
    await fixedAssetsApi.addAdditionalCost(id, { amount: additionalCostAmount.value ?? 0 })
    showAdditionalCostDialog.value = false
    await refreshAll()
  } catch {
    errorMessage.value = 'Failed to add Additional Cost. It must be Acquired or In Service, and the Amount must be positive.'
  } finally {
    busy.value = false
  }
}

// --- Submit Capitalization ---
const showCapitalizationDialog = ref(false)
const capitalizationForm = reactive({
  fiscalPeriodId: '',
  postingDateInput: new Date(),
  offsetAccountId: ''
})

function openCapitalizationDialog() {
  capitalizationForm.fiscalPeriodId = ''
  capitalizationForm.postingDateInput = new Date()
  capitalizationForm.offsetAccountId = ''
  errorMessage.value = null
  showCapitalizationDialog.value = true
}

async function submitCapitalization() {
  busy.value = true
  errorMessage.value = null
  try {
    await fixedAssetsApi.submitCapitalization(id, {
      fiscalPeriodId: capitalizationForm.fiscalPeriodId,
      postingDate: toIsoDate(capitalizationForm.postingDateInput),
      offsetAccountId: capitalizationForm.offsetAccountId || null
    })
    showCapitalizationDialog.value = false
    await refreshAll()
  } catch {
    errorMessage.value = 'Failed to submit Capitalization. The Fixed Asset must be Acquired, and the Fiscal Period must be Open.'
  } finally {
    busy.value = false
  }
}

// --- Transfer ---
const showTransferDialog = ref(false)
const transferForm = reactive({
  toLocation: '',
  toDepartmentId: '',
  toCustodianName: '',
  reason: ''
})

function openTransferDialog() {
  transferForm.toLocation = ''
  transferForm.toDepartmentId = ''
  transferForm.toCustodianName = ''
  transferForm.reason = ''
  errorMessage.value = null
  showTransferDialog.value = true
}

async function transfer() {
  busy.value = true
  errorMessage.value = null
  try {
    await fixedAssetsApi.transfer(id, {
      toLocation: transferForm.toLocation || null,
      toDepartmentId: transferForm.toDepartmentId || null,
      toCustodianName: transferForm.toCustodianName || null,
      reason: transferForm.reason || null
    })
    showTransferDialog.value = false
    await refreshAll()
  } catch {
    errorMessage.value = 'Failed to Transfer Fixed Asset. It must be In Service.'
  } finally {
    busy.value = false
  }
}

// --- Revalue ---
const showRevalueDialog = ref(false)
const revalueForm = reactive({
  newValue: null as number | null,
  reason: '',
  appraisedBy: ''
})

function openRevalueDialog() {
  revalueForm.newValue = null
  revalueForm.reason = ''
  revalueForm.appraisedBy = ''
  errorMessage.value = null
  showRevalueDialog.value = true
}

async function revalue() {
  busy.value = true
  errorMessage.value = null
  try {
    await fixedAssetsApi.revalue(id, {
      newValue: revalueForm.newValue ?? 0,
      reason: revalueForm.reason || null,
      appraisedBy: revalueForm.appraisedBy || null
    })
    showRevalueDialog.value = false
    await refreshAll()
  } catch {
    errorMessage.value = 'Failed to Revalue Fixed Asset. It must be In Service, and the New Value must be positive.'
  } finally {
    busy.value = false
  }
}

// --- Submit Disposal ---
const showDisposalDialog = ref(false)
const disposalForm = reactive({
  disposalKind: 'Sale' as DisposalKind,
  disposalProceeds: null as number | null,
  reason: '',
  fiscalPeriodId: '',
  postingDateInput: new Date(),
  offsetAccountId: '',
  gainLossAccountId: ''
})

const showDisposalProceeds = computed(() => disposalForm.disposalKind === 'Sale')

function openDisposalDialog() {
  disposalForm.disposalKind = 'Sale'
  disposalForm.disposalProceeds = null
  disposalForm.reason = ''
  disposalForm.fiscalPeriodId = ''
  disposalForm.postingDateInput = new Date()
  disposalForm.offsetAccountId = ''
  disposalForm.gainLossAccountId = ''
  errorMessage.value = null
  showDisposalDialog.value = true
}

async function submitDisposal() {
  busy.value = true
  errorMessage.value = null
  try {
    await fixedAssetsApi.submitDisposal(id, {
      disposalKind: disposalForm.disposalKind,
      disposalProceeds: showDisposalProceeds.value ? disposalForm.disposalProceeds ?? 0 : 0,
      reason: disposalForm.reason || null,
      fiscalPeriodId: disposalForm.fiscalPeriodId,
      postingDate: toIsoDate(disposalForm.postingDateInput),
      offsetAccountId: disposalForm.offsetAccountId || null,
      gainLossAccountId: disposalForm.gainLossAccountId
    })
    showDisposalDialog.value = false
    await refreshAll()
  } catch {
    errorMessage.value = 'Failed to submit Disposal. The Fixed Asset must be In Service, and the Fiscal Period must be Open.'
  } finally {
    busy.value = false
  }
}

function statusSeverity(status: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
  switch (status) {
    case 'InService':
      return 'success'
    case 'Acquired':
      return 'info'
    case 'Disposed':
    case 'Retired':
      return 'secondary'
    default:
      return 'warn'
  }
}

/** Draft -> Acquired -> InService -> Disposed/Retired (docs/specifications/usecases/finance/
 * FixedAssetManagement.md, Lifecycle). "Capitalized" is a transient moment inside Acquired -> InService,
 * never a persisted Status - so it is shown only as a connecting step, never a reachable node. */
const LIFECYCLE_STEPS = ['Draft', 'Acquired', 'InService', 'Disposed / Retired']

function lifecycleStepIndex(status: string | undefined): number {
  switch (status) {
    case 'Draft':
      return 0
    case 'Acquired':
      return 1
    case 'InService':
      return 2
    case 'Disposed':
    case 'Retired':
      return 3
    default:
      return -1
  }
}

onMounted(() => {
  refreshAll()
  loadFiscalYears()
  loadAccounts()
})
</script>

<template>
  <div v-if="asset" class="fixed-asset-detail">
    <div class="fixed-asset-detail__header">
      <h1>{{ asset.assetNumber }} - {{ asset.assetName }}</h1>
      <Tag :value="asset.status" :severity="statusSeverity(asset.status)" />
    </div>

    <p v-if="errorMessage" class="fixed-asset-detail__error">{{ errorMessage }}</p>

    <div class="fixed-asset-detail__lifecycle">
      <span
        v-for="(step, index) in LIFECYCLE_STEPS" :key="step"
        class="fixed-asset-detail__lifecycle-step"
        :class="{ 'fixed-asset-detail__lifecycle-step--active': index <= lifecycleStepIndex(asset.status) }"
      >
        {{ step }}
      </span>
    </div>

    <dl class="fixed-asset-detail__meta">
      <dt>Asset Category</dt>
      <dd>{{ asset.assetCategoryId }}</dd>
      <dt>Acquisition Date</dt>
      <dd>{{ asset.acquisitionDate ?? '-' }}</dd>
      <dt>Acquisition / Additional / Capitalized Cost</dt>
      <dd>{{ asset.acquisitionCost }} / {{ asset.additionalCost }} / {{ asset.capitalizedCost }}</dd>
      <dt>Capitalized Cost As Posted</dt>
      <dd>{{ asset.capitalizedCostAsPosted ?? '-' }}</dd>
      <dt>Supplier</dt>
      <dd>{{ asset.supplierId ?? '-' }}</dd>
      <dt>Supplier Invoice</dt>
      <dd>
        <router-link v-if="asset.supplierInvoiceId" :to="`/finance/supplier-invoices/${asset.supplierInvoiceId}`">
          {{ asset.supplierInvoiceId }}
        </router-link>
        <span v-else>-</span>
      </dd>
      <dt>Location</dt>
      <dd>{{ asset.locationDescription ?? '-' }} {{ asset.warehouseLocationId ? `(${asset.warehouseLocationId})` : '' }}</dd>
      <dt>Department</dt>
      <dd>{{ asset.departmentId ?? '-' }}</dd>
      <dt>Custodian</dt>
      <dd>{{ asset.custodianName ?? '-' }}</dd>
      <dt>Currency</dt>
      <dd>{{ asset.currencyId ?? '-' }}</dd>
      <dt>Capitalization Voucher</dt>
      <dd>
        <router-link v-if="asset.capitalizationVoucherId" :to="`/finance/vouchers/${asset.capitalizationVoucherId}`">
          {{ asset.capitalizationVoucherId }}
        </router-link>
        <span v-else>-</span>
      </dd>
      <dt>Disposal Voucher</dt>
      <dd>
        <router-link v-if="asset.disposalVoucherId" :to="`/finance/vouchers/${asset.disposalVoucherId}`">
          {{ asset.disposalVoucherId }}
        </router-link>
        <span v-else>-</span>
      </dd>
      <template v-if="asset.disposalDate">
        <dt>Disposal Date / Proceeds</dt>
        <dd>{{ asset.disposalDate }} / {{ asset.disposalProceeds }}</dd>
        <dt>Disposal Reason</dt>
        <dd>{{ asset.disposalReason ?? '-' }}</dd>
      </template>
      <template v-if="asset.retirementDate">
        <dt>Retirement Date</dt>
        <dd>{{ asset.retirementDate }}</dd>
        <dt>Retirement Reason</dt>
        <dd>{{ asset.retirementReason ?? '-' }}</dd>
      </template>
      <dt>Remark</dt>
      <dd>{{ asset.remark ?? '-' }}</dd>
    </dl>

    <div class="fixed-asset-detail__actions">
      <Button
        v-if="asset.status === 'Draft' && auth.hasPermission('Finance.FixedAsset.Acquire')"
        label="Acquire"
        :loading="busy"
        @click="openAcquireDialog"
      />
      <Button
        v-if="['Acquired', 'InService'].includes(asset.status) && auth.hasPermission('Finance.FixedAsset.Update')"
        label="Add Additional Cost"
        severity="secondary"
        :loading="busy"
        @click="openAdditionalCostDialog"
      />
      <Button
        v-if="asset.status === 'Acquired' && !asset.workflowInstanceId && auth.hasPermission('Finance.FixedAsset.Capitalize')"
        label="Submit Capitalization"
        severity="success"
        :loading="busy"
        @click="openCapitalizationDialog"
      />
      <Button
        v-if="asset.status === 'InService' && auth.hasPermission('Finance.FixedAsset.Transfer')"
        label="Transfer"
        severity="secondary"
        :loading="busy"
        @click="openTransferDialog"
      />
      <Button
        v-if="asset.status === 'InService' && auth.hasPermission('Finance.FixedAsset.Revalue')"
        label="Revalue"
        severity="secondary"
        :loading="busy"
        @click="openRevalueDialog"
      />
      <Button
        v-if="asset.status === 'InService' && !asset.workflowInstanceId && auth.hasPermission('Finance.FixedAsset.Dispose')"
        label="Submit Disposal"
        severity="danger"
        :loading="busy"
        @click="openDisposalDialog"
      />
      <span v-if="asset.workflowInstanceId" class="fixed-asset-detail__pending-hint">
        A Capitalization/Disposal approval is pending on this Fixed Asset (Workflow Instance {{ asset.workflowInstanceId }}). Use the
        Approvals inbox to Approve/Reject it.
      </span>
    </div>

    <h2>Depreciation</h2>
    <div v-if="depreciationSchedule" class="fixed-asset-detail__depreciation">
      <dl class="fixed-asset-detail__meta">
        <dt>Method</dt>
        <dd>{{ depreciationSchedule.method }}</dd>
        <dt>Accumulated Depreciation</dt>
        <dd>{{ depreciationSchedule.accumulatedDepreciation }}</dd>
        <dt>Net Book Value</dt>
        <dd>{{ depreciationSchedule.netBookValue }}</dd>
      </dl>
      <router-link :to="`/finance/depreciation-schedules/${depreciationSchedule.id}`">View Depreciation Schedule</router-link>
    </div>
    <div v-else class="fixed-asset-detail__depreciation">
      <p class="fixed-asset-detail__hint">This Fixed Asset has no Active Depreciation Schedule yet.</p>
      <router-link
        v-if="asset.status === 'InService' && auth.hasPermission('Finance.DepreciationSchedule.Create')"
        :to="`/finance/depreciation-schedules/new?fixedAssetId=${id}`"
      >
        Create Depreciation Schedule
      </router-link>
    </div>

    <h2>Transfer History</h2>
    <DataTable :value="history?.transferHistory ?? []" dataKey="id">
      <Column field="transferDate" header="Date" />
      <Column header="From -> To Location">
        <template #body="{ data }">{{ data.fromLocation ?? '-' }} -&gt; {{ data.toLocation ?? '-' }}</template>
      </Column>
      <Column header="From -> To Department">
        <template #body="{ data }">{{ data.fromDepartmentId ?? '-' }} -&gt; {{ data.toDepartmentId ?? '-' }}</template>
      </Column>
      <Column header="From -> To Custodian">
        <template #body="{ data }">{{ data.fromCustodianName ?? '-' }} -&gt; {{ data.toCustodianName ?? '-' }}</template>
      </Column>
      <Column header="Reason">
        <template #body="{ data }">{{ data.reason ?? '-' }}</template>
      </Column>
    </DataTable>

    <h2>Valuation History</h2>
    <DataTable :value="history?.valuationHistory ?? []" dataKey="id">
      <Column field="valuationDate" header="Date" />
      <Column field="previousValue" header="Previous Value" />
      <Column field="newValue" header="New Value" />
      <Column header="Reason">
        <template #body="{ data }">{{ data.revaluationReason ?? '-' }}</template>
      </Column>
      <Column header="Appraised By">
        <template #body="{ data }">{{ data.appraisedBy ?? '-' }}</template>
      </Column>
    </DataTable>

    <h2>Status History</h2>
    <DataTable :value="history?.statusHistory ?? []" dataKey="id">
      <Column header="Change">
        <template #body="{ data }">{{ data.fromStatus }} -&gt; {{ data.toStatus }}</template>
      </Column>
      <Column field="changedAtUtc" header="Changed At" />
      <Column header="Reason">
        <template #body="{ data }">{{ data.reason ?? '-' }}</template>
      </Column>
    </DataTable>

    <Dialog v-model:visible="showAcquireDialog" header="Acquire Fixed Asset" modal :style="{ width: '28rem' }">
      <div class="fixed-asset-detail__field">
        <label for="acquisitionDate">Acquisition Date</label>
        <DatePicker id="acquisitionDate" v-model="acquireForm.acquisitionDateInput" showIcon />
      </div>
      <div class="fixed-asset-detail__field">
        <label for="acquisitionCost">Acquisition Cost</label>
        <InputNumber id="acquisitionCost" v-model="acquireForm.acquisitionCost" mode="decimal" :minFractionDigits="2" />
      </div>
      <div class="fixed-asset-detail__field">
        <label for="acquireSupplierId">Supplier Id (optional)</label>
        <InputText id="acquireSupplierId" v-model="acquireForm.supplierId" />
      </div>
      <div class="fixed-asset-detail__field">
        <label for="acquireSupplierInvoiceId">Supplier Invoice Id (optional)</label>
        <InputText id="acquireSupplierInvoiceId" v-model="acquireForm.supplierInvoiceId" />
      </div>
      <div class="fixed-asset-detail__field">
        <label for="acquireCurrencyId">Currency Id</label>
        <InputText id="acquireCurrencyId" v-model="acquireForm.currencyId" />
      </div>
      <template #footer>
        <Button label="Cancel" text @click="showAcquireDialog = false" />
        <Button label="Acquire" :loading="busy" @click="acquire" />
      </template>
    </Dialog>

    <Dialog v-model:visible="showAdditionalCostDialog" header="Add Additional Cost" modal :style="{ width: '24rem' }">
      <div class="fixed-asset-detail__field">
        <label for="additionalCostAmount">Amount</label>
        <InputNumber id="additionalCostAmount" v-model="additionalCostAmount" mode="decimal" :minFractionDigits="2" />
      </div>
      <template #footer>
        <Button label="Cancel" text @click="showAdditionalCostDialog = false" />
        <Button label="Add" :loading="busy" @click="addAdditionalCost" />
      </template>
    </Dialog>

    <Dialog v-model:visible="showCapitalizationDialog" header="Submit Capitalization" modal :style="{ width: '28rem' }">
      <p class="fixed-asset-detail__hint">
        Approval posts a Voucher for the Capitalized Cost and moves this Fixed Asset straight to In Service.
      </p>
      <div class="fixed-asset-detail__field">
        <label for="capitalizationFiscalPeriodId">Fiscal Period</label>
        <Select
          id="capitalizationFiscalPeriodId" v-model="capitalizationForm.fiscalPeriodId" :options="periodOptions"
          optionLabel="label" optionValue="value" filter placeholder="Select an Open Fiscal Period"
        />
      </div>
      <div class="fixed-asset-detail__field">
        <label for="capitalizationPostingDate">Posting Date</label>
        <DatePicker id="capitalizationPostingDate" v-model="capitalizationForm.postingDateInput" showIcon />
      </div>
      <div class="fixed-asset-detail__field">
        <label for="capitalizationOffsetAccountId">Offset Account (optional)</label>
        <Select
          id="capitalizationOffsetAccountId" v-model="capitalizationForm.offsetAccountId" :options="accountOptions"
          optionLabel="label" optionValue="value" filter showClear placeholder="Select the Offset Account"
        />
      </div>
      <template #footer>
        <Button label="Cancel" text @click="showCapitalizationDialog = false" />
        <Button label="Submit" :loading="busy" @click="submitCapitalization" />
      </template>
    </Dialog>

    <Dialog v-model:visible="showTransferDialog" header="Transfer Fixed Asset" modal :style="{ width: '28rem' }">
      <div class="fixed-asset-detail__field">
        <label for="transferToLocation">To Location (optional)</label>
        <InputText id="transferToLocation" v-model="transferForm.toLocation" />
      </div>
      <div class="fixed-asset-detail__field">
        <label for="transferToDepartmentId">To Department Id (optional)</label>
        <InputText id="transferToDepartmentId" v-model="transferForm.toDepartmentId" />
      </div>
      <div class="fixed-asset-detail__field">
        <label for="transferToCustodianName">To Custodian Name (optional)</label>
        <InputText id="transferToCustodianName" v-model="transferForm.toCustodianName" />
      </div>
      <div class="fixed-asset-detail__field">
        <label for="transferReason">Reason (optional)</label>
        <InputText id="transferReason" v-model="transferForm.reason" />
      </div>
      <template #footer>
        <Button label="Cancel" text @click="showTransferDialog = false" />
        <Button label="Transfer" :loading="busy" @click="transfer" />
      </template>
    </Dialog>

    <Dialog v-model:visible="showRevalueDialog" header="Revalue Fixed Asset" modal :style="{ width: '28rem' }">
      <div class="fixed-asset-detail__field">
        <label for="revalueNewValue">New Value</label>
        <InputNumber id="revalueNewValue" v-model="revalueForm.newValue" mode="decimal" :minFractionDigits="2" />
      </div>
      <div class="fixed-asset-detail__field">
        <label for="revalueReason">Reason (optional)</label>
        <InputText id="revalueReason" v-model="revalueForm.reason" />
      </div>
      <div class="fixed-asset-detail__field">
        <label for="revalueAppraisedBy">Appraised By (optional)</label>
        <InputText id="revalueAppraisedBy" v-model="revalueForm.appraisedBy" />
      </div>
      <template #footer>
        <Button label="Cancel" text @click="showRevalueDialog = false" />
        <Button label="Revalue" :loading="busy" @click="revalue" />
      </template>
    </Dialog>

    <Dialog v-model:visible="showDisposalDialog" header="Submit Disposal" modal :style="{ width: '28rem' }">
      <div class="fixed-asset-detail__field">
        <label for="disposalKind">Disposal Kind</label>
        <Select id="disposalKind" v-model="disposalForm.disposalKind" :options="DISPOSAL_KINDS" />
      </div>
      <div v-if="showDisposalProceeds" class="fixed-asset-detail__field">
        <label for="disposalProceeds">Disposal Proceeds</label>
        <InputNumber id="disposalProceeds" v-model="disposalForm.disposalProceeds" mode="decimal" :minFractionDigits="2" />
      </div>
      <div class="fixed-asset-detail__field">
        <label for="disposalReason">Reason (optional)</label>
        <InputText id="disposalReason" v-model="disposalForm.reason" />
      </div>
      <div class="fixed-asset-detail__field">
        <label for="disposalFiscalPeriodId">Fiscal Period</label>
        <Select
          id="disposalFiscalPeriodId" v-model="disposalForm.fiscalPeriodId" :options="periodOptions"
          optionLabel="label" optionValue="value" filter placeholder="Select an Open Fiscal Period"
        />
      </div>
      <div class="fixed-asset-detail__field">
        <label for="disposalPostingDate">Posting Date</label>
        <DatePicker id="disposalPostingDate" v-model="disposalForm.postingDateInput" showIcon />
      </div>
      <div class="fixed-asset-detail__field">
        <label for="disposalOffsetAccountId">Offset Account (optional)</label>
        <Select
          id="disposalOffsetAccountId" v-model="disposalForm.offsetAccountId" :options="accountOptions"
          optionLabel="label" optionValue="value" filter showClear placeholder="Select the Offset Account"
        />
      </div>
      <div class="fixed-asset-detail__field">
        <label for="disposalGainLossAccountId">Gain / Loss Account</label>
        <Select
          id="disposalGainLossAccountId" v-model="disposalForm.gainLossAccountId" :options="accountOptions"
          optionLabel="label" optionValue="value" filter placeholder="Select the Gain / Loss Account"
        />
      </div>
      <template #footer>
        <Button label="Cancel" text @click="showDisposalDialog = false" />
        <Button label="Submit" severity="danger" :loading="busy" @click="submitDisposal" />
      </template>
    </Dialog>

    <AttachmentPanel entity-type="Finance.FixedAsset" :entity-id="id" />
  </div>
</template>

<style scoped>
.fixed-asset-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.fixed-asset-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.fixed-asset-detail__error {
  color: var(--p-red-500, #e24c4c);
}
.fixed-asset-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin: 1rem 0;
  flex-wrap: wrap;
  align-items: center;
}
.fixed-asset-detail__pending-hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 28rem;
}
.fixed-asset-detail__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 26rem;
}
.fixed-asset-detail__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
.fixed-asset-detail__lifecycle {
  display: flex;
  gap: 0.5rem;
  margin: 0.75rem 0 1rem;
}
.fixed-asset-detail__lifecycle-step {
  padding: 0.25rem 0.75rem;
  border-radius: 999px;
  background: var(--p-surface-200, #e5e7eb);
  color: var(--p-text-muted-color, #6b7280);
  font-size: 0.85rem;
}
.fixed-asset-detail__depreciation {
  margin-bottom: 1.5rem;
}
.fixed-asset-detail__lifecycle-step--active {
  background: var(--p-primary-color, #3b82f6);
  color: var(--p-primary-contrast-color, #ffffff);
}
</style>
