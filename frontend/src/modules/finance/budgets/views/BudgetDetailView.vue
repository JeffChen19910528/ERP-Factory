<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import Dialog from 'primevue/dialog'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import Select from 'primevue/select'
import { budgetsApi } from '../api'
import { fiscalYearsApi } from '../../fiscal-years/api'
import { accountsApi } from '../../accounts/api'
import { workflowApi } from '../../../../api/workflow'
import AttachmentPanel from '../../../core/attachments/components/AttachmentPanel.vue'
import { useAuthStore } from '../../../../stores/auth'
import {
  BUDGET_CATEGORIES,
  type BudgetCategory,
  type BudgetDefinitionDto,
  type BudgetLineRequest,
  type BudgetVersionDto
} from '../types'
import { budgetStatusSeverity } from '../status'
import type { FiscalYearDto } from '../../fiscal-years/types'
import type { AccountDto } from '../../accounts/types'

const route = useRoute()
const router = useRouter()
const auth = useAuthStore()
const id = route.params.id as string

const definition = ref<BudgetDefinitionDto | null>(null)
const fiscalYears = ref<FiscalYearDto[]>([])
const accounts = ref<AccountDto[]>([])
const busy = ref(false)
const errorMessage = ref<string | null>(null)

const showRejectDialog = ref(false)
const rejectReason = ref('')
const showSubmitDialog = ref(false)
const showFreezeDialog = ref(false)
const showReviseDialog = ref(false)
const showAddLineDialog = ref(false)
const showAllocateDialog = ref(false)

/** The Definition's current Version - the only Version that can be edited, submitted, approved or frozen
 * (docs/specifications/usecases/finance/BudgetManagement.md, Business Rule 2). */
const currentVersion = computed<BudgetVersionDto | null>(
  () => definition.value?.versions.find((version) => version.id === definition.value?.currentVersionId) ?? null
)

const priorVersions = computed<BudgetVersionDto[]>(() =>
  definition.value ? definition.value.versions.filter((version) => version.id !== definition.value?.currentVersionId) : []
)

/** Lines are immutable once the owning Version leaves Draft (Business Rule 3); a Frozen Version rejects
 * every line change outright (BUDGET_VERSION_IS_FROZEN). This gate is a UX aid - the backend re-checks. */
const canEditLines = computed(
  () => currentVersion.value?.status === 'Draft' && auth.hasPermission('Finance.Budget.Create')
)

const canSubmit = computed(
  () =>
    currentVersion.value?.status === 'Draft' &&
    (currentVersion.value?.lines.length ?? 0) > 0 &&
    auth.hasPermission('Finance.Budget.Submit')
)

const canFreeze = computed(
  () => currentVersion.value?.status === 'Approved' && auth.hasPermission('Finance.Budget.Freeze')
)

const canRevise = computed(
  () => currentVersion.value?.status === 'Frozen' && auth.hasPermission('Finance.Budget.Revise')
)

/** A Line's Fiscal Period must belong to the Definition's own Fiscal Year (FISCAL_PERIOD_NOT_IN_FISCAL_YEAR),
 * so the picker only ever offers that Fiscal Year's own Periods. */
const periodOptions = computed(() => {
  const year = fiscalYears.value.find((candidate) => candidate.id === definition.value?.fiscalYearId)
  if (!year) return []
  return year.periods.map((period) => ({
    label: `P${period.periodNumber} (${period.startDate} to ${period.endDate})`,
    value: period.id
  }))
})

const accountOptions = computed(() => accounts.value.map((a) => ({ label: `${a.accountCode} - ${a.accountName}`, value: a.id })))

function periodLabel(periodId: string): string {
  const option = periodOptions.value.find((o) => o.value === periodId)
  return option ? option.label : periodId
}

function accountLabel(accountId: string): string {
  const option = accountOptions.value.find((o) => o.value === accountId)
  return option ? option.label : accountId
}

function fiscalYearLabel(fiscalYearId: string): string {
  const year = fiscalYears.value.find((candidate) => candidate.id === fiscalYearId)
  return year ? year.code : fiscalYearId
}

interface LineFormRow {
  accountId: string
  fiscalPeriodId: string
  departmentId: string
  costCenter: string
  project: string
  currencyId: string
  amount: number | null
  category: BudgetCategory
}

function newLineRow(): LineFormRow {
  return {
    accountId: '',
    fiscalPeriodId: '',
    departmentId: '',
    costCenter: '',
    project: '',
    currencyId: '',
    amount: null,
    category: 'Other'
  }
}

function toLineRequest(row: LineFormRow): BudgetLineRequest {
  return {
    accountId: row.accountId,
    fiscalPeriodId: row.fiscalPeriodId,
    departmentId: row.departmentId || null,
    costCenter: row.costCenter || null,
    project: row.project || null,
    currencyId: row.currencyId || null,
    amount: row.amount ?? 0,
    category: row.category
  }
}

const addLineForm = reactive<LineFormRow>(newLineRow())

const allocateLines = ref<LineFormRow[]>([])

const allocateTotal = computed(() => allocateLines.value.reduce((sum, row) => sum + (row.amount ?? 0), 0))

async function load() {
  definition.value = await budgetsApi.getById(id)
}

async function loadFiscalYears() {
  const result = await fiscalYearsApi.search(1, 100)
  fiscalYears.value = result.items
}

async function loadAccounts() {
  const result = await accountsApi.search(1, 500, { status: 'Active' })
  accounts.value = result.items.filter((a) => a.isPostingAllowed)
}

function openAddLineDialog() {
  Object.assign(addLineForm, newLineRow())
  errorMessage.value = null
  showAddLineDialog.value = true
}

/** The bulk Allocation editor is seeded with the current Draft Version's own Lines, so "edit the existing
 * allocation" and "review the Lines a Revision just copied" are the same single, replace-in-one-call
 * operation the backend already exposes (AllocateLines, Business Rule 4). */
function openAllocateDialog() {
  errorMessage.value = null
  allocateLines.value = (currentVersion.value?.lines ?? []).map((line) => ({
    accountId: line.accountId,
    fiscalPeriodId: line.fiscalPeriodId,
    departmentId: line.departmentId ?? '',
    costCenter: line.costCenter ?? '',
    project: line.project ?? '',
    currencyId: line.currencyId ?? '',
    amount: line.amount,
    category: line.category
  }))
  if (allocateLines.value.length === 0) {
    allocateLines.value = [newLineRow()]
  }
  showAllocateDialog.value = true
}

function addAllocationRow() {
  allocateLines.value.push(newLineRow())
}

function removeAllocationRow(index: number) {
  allocateLines.value.splice(index, 1)
}

const LINE_ERROR_MESSAGE =
  'Failed to save Budget Lines. The Version must still be Draft, every Account must be Posting Allowed and Active, every Fiscal Period must belong to this Budget’s own Fiscal Year, and every Amount must be greater than zero.'

async function addLine() {
  busy.value = true
  errorMessage.value = null
  try {
    await budgetsApi.addLine(id, toLineRequest(addLineForm))
    showAddLineDialog.value = false
    await load()
  } catch {
    errorMessage.value = LINE_ERROR_MESSAGE
  } finally {
    busy.value = false
  }
}

async function saveAllocation() {
  busy.value = true
  errorMessage.value = null
  try {
    await budgetsApi.allocateLines(id, allocateLines.value.map(toLineRequest))
    showAllocateDialog.value = false
    await load()
  } catch {
    errorMessage.value = LINE_ERROR_MESSAGE
  } finally {
    busy.value = false
  }
}

async function submit() {
  busy.value = true
  errorMessage.value = null
  try {
    await budgetsApi.submit(id)
    showSubmitDialog.value = false
    await load()
  } catch {
    errorMessage.value = 'Failed to submit Budget. The current Version must still be Draft and have at least one Line.'
  } finally {
    busy.value = false
  }
}

async function approve() {
  if (!definition.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.approve(definition.value.workflowInstanceId)
    await load()
  } finally {
    busy.value = false
  }
}

async function reject() {
  if (!definition.value?.workflowInstanceId) return
  busy.value = true
  try {
    await workflowApi.reject(definition.value.workflowInstanceId, rejectReason.value)
    showRejectDialog.value = false
    await load()
  } finally {
    busy.value = false
  }
}

async function freeze() {
  busy.value = true
  errorMessage.value = null
  try {
    await budgetsApi.freeze(id)
    showFreezeDialog.value = false
    await load()
  } catch {
    errorMessage.value = 'Failed to freeze Budget Version. It must be Approved (BUDGET_VERSION_NOT_APPROVED).'
  } finally {
    busy.value = false
  }
}

async function revise() {
  busy.value = true
  errorMessage.value = null
  try {
    await budgetsApi.revise(id)
    showReviseDialog.value = false
    await load()
    openAllocateDialog()
  } catch {
    errorMessage.value = 'Failed to create a Revision. The current Version must be Frozen (BUDGET_VERSION_NOT_FROZEN).'
  } finally {
    busy.value = false
  }
}

onMounted(() => {
  load()
  loadFiscalYears()
  loadAccounts()
})
</script>

<template>
  <div v-if="definition" class="budget-detail">
    <div class="budget-detail__header">
      <h1>{{ definition.name }}</h1>
      <Tag :value="definition.status" :severity="budgetStatusSeverity(definition.status)" />
    </div>

    <p v-if="errorMessage" class="budget-detail__error">{{ errorMessage }}</p>

    <dl class="budget-detail__meta">
      <dt>Fiscal Year</dt>
      <dd>{{ fiscalYearLabel(definition.fiscalYearId) }}</dd>
      <dt>Scenario</dt>
      <dd>{{ definition.scenario }}</dd>
      <dt>Description</dt>
      <dd>{{ definition.description ?? '-' }}</dd>
      <dt>Current Version</dt>
      <dd>
        v{{ definition.currentVersionNumber }}
        <Tag
          v-if="currentVersion" :value="currentVersion.status"
          :severity="budgetStatusSeverity(currentVersion.status)"
        />
      </dd>
      <dt>Current Version Total</dt>
      <dd>{{ definition.currentVersionTotalAmount }}</dd>
      <template v-if="definition.rejectionReason">
        <dt>Rejection Reason</dt>
        <dd>{{ definition.rejectionReason }}</dd>
      </template>
    </dl>

    <div class="budget-detail__actions">
      <Button v-if="canSubmit" label="Submit for Approval" :loading="busy" @click="showSubmitDialog = true" />
      <template v-if="definition.status === 'PendingApproval' && definition.workflowInstanceId">
        <Button label="Approve" severity="success" :loading="busy" @click="approve" />
        <Button label="Reject" severity="danger" :loading="busy" @click="showRejectDialog = true" />
      </template>
      <Button v-if="canFreeze" label="Freeze" severity="warn" :loading="busy" @click="showFreezeDialog = true" />
      <Button v-if="canRevise" label="Create Revision" :loading="busy" @click="showReviseDialog = true" />
    </div>

    <div class="budget-detail__actions">
      <Button
        label="Budget vs Actual" text icon="pi pi-table"
        @click="router.push({ name: 'finance-budget-vs-actual', params: { id } })"
      />
      <Button
        label="Utilization" text icon="pi pi-chart-bar"
        @click="router.push({ name: 'finance-budget-utilization', params: { id } })"
      />
      <Button
        label="Variance" text icon="pi pi-arrows-h"
        @click="router.push({ name: 'finance-budget-variance', params: { id } })"
      />
    </div>

    <div class="budget-detail__section-header">
      <h2>Budget Lines (v{{ definition.currentVersionNumber }})</h2>
      <div class="budget-detail__actions">
        <Button v-if="canEditLines" label="Add Line" icon="pi pi-plus" size="small" @click="openAddLineDialog" />
        <Button
          v-if="canEditLines" label="Bulk Allocate" icon="pi pi-list" size="small" outlined
          @click="openAllocateDialog"
        />
      </div>
    </div>

    <p v-if="currentVersion && currentVersion.status !== 'Draft'" class="budget-detail__hint">
      Lines are immutable once the Version leaves Draft. A Frozen Version rejects every further line change
      (<code>BUDGET_VERSION_IS_FROZEN</code>) - create a Revision to plan a change.
    </p>

    <DataTable :value="currentVersion?.lines ?? []" dataKey="id">
      <Column header="Account">
        <template #body="{ data }">{{ accountLabel(data.accountId) }}</template>
      </Column>
      <Column header="Fiscal Period">
        <template #body="{ data }">{{ periodLabel(data.fiscalPeriodId) }}</template>
      </Column>
      <Column header="Department">
        <template #body="{ data }">{{ data.departmentId ?? '-' }}</template>
      </Column>
      <Column header="Cost Center">
        <template #body="{ data }">{{ data.costCenter ?? '-' }}</template>
      </Column>
      <Column header="Project">
        <template #body="{ data }">{{ data.project ?? '-' }}</template>
      </Column>
      <Column header="Currency">
        <template #body="{ data }">{{ data.currencyId ?? '-' }}</template>
      </Column>
      <Column field="category" header="Category" />
      <Column field="amount" header="Amount" />
    </DataTable>

    <h2>Version History</h2>
    <p class="budget-detail__hint">
      Every prior Version is retained immutably - a Revision supersedes its source Version, it never deletes it.
    </p>
    <DataTable :value="priorVersions" dataKey="id">
      <Column header="Version">
        <template #body="{ data }">v{{ data.versionNumber }}</template>
      </Column>
      <Column header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" :severity="budgetStatusSeverity(data.status)" />
        </template>
      </Column>
      <Column field="totalAmount" header="Total Amount" />
      <Column header="Lines">
        <template #body="{ data }">{{ data.lines.length }}</template>
      </Column>
      <Column header="Created From">
        <template #body="{ data }">{{ data.createdFromVersionId ?? '-' }}</template>
      </Column>
    </DataTable>

    <Dialog v-model:visible="showSubmitDialog" header="Submit Budget for Approval" modal :style="{ width: '30rem' }">
      <p class="budget-detail__hint">
        Submitting starts a real Workflow approval instance. Both this Budget and its current Version move to
        Pending Approval, and its Lines become immutable. Approve and Reject are then the Workflow module's own
        generic actions - never a Budget-specific decision.
      </p>
      <template #footer>
        <Button label="Cancel" text @click="showSubmitDialog = false" />
        <Button label="Submit" :loading="busy" @click="submit" />
      </template>
    </Dialog>

    <Dialog v-model:visible="showRejectDialog" header="Reject Budget" modal :style="{ width: '26rem' }">
      <InputText v-model="rejectReason" placeholder="Reason" />
      <template #footer>
        <Button label="Cancel" text @click="showRejectDialog = false" />
        <Button label="Reject" severity="danger" :loading="busy" @click="reject" />
      </template>
    </Dialog>

    <Dialog v-model:visible="showFreezeDialog" header="Freeze Budget Version" modal :style="{ width: '30rem' }">
      <p class="budget-detail__hint">
        Freezing locks this Approved Version against every further line change - this feature's own equivalent of
        a Fiscal Period lock. A frozen plan can still be changed, but only by creating a Revision.
      </p>
      <template #footer>
        <Button label="Cancel" text @click="showFreezeDialog = false" />
        <Button label="Freeze" severity="warn" :loading="busy" @click="freeze" />
      </template>
    </Dialog>

    <Dialog v-model:visible="showReviseDialog" header="Create Budget Revision" modal :style="{ width: '30rem' }">
      <p class="budget-detail__hint">
        A Revision marks this Frozen Version Superseded (retained forever, never deleted) and creates a new Draft
        Version with its Lines copied unchanged, ready to review and edit before re-submitting for approval.
      </p>
      <template #footer>
        <Button label="Cancel" text @click="showReviseDialog = false" />
        <Button label="Create Revision" :loading="busy" @click="revise" />
      </template>
    </Dialog>

    <Dialog v-model:visible="showAddLineDialog" header="Add Budget Line" modal :style="{ width: '40rem' }">
      <div class="budget-detail__row">
        <div class="budget-detail__field">
          <label for="lineAccount">Account</label>
          <Select
            id="lineAccount" v-model="addLineForm.accountId" :options="accountOptions" optionLabel="label"
            optionValue="value" filter placeholder="Select a Posting Allowed Account"
          />
        </div>
        <div class="budget-detail__field">
          <label for="linePeriod">Fiscal Period</label>
          <Select
            id="linePeriod" v-model="addLineForm.fiscalPeriodId" :options="periodOptions" optionLabel="label"
            optionValue="value" filter placeholder="Select a Fiscal Period"
          />
        </div>
      </div>
      <div class="budget-detail__row">
        <div class="budget-detail__field">
          <label for="lineDepartment">Department Id (optional)</label>
          <InputText id="lineDepartment" v-model="addLineForm.departmentId" />
        </div>
        <div class="budget-detail__field">
          <label for="lineCostCenter">Cost Center (optional)</label>
          <InputText id="lineCostCenter" v-model="addLineForm.costCenter" />
        </div>
      </div>
      <div class="budget-detail__row">
        <div class="budget-detail__field">
          <label for="lineProject">Project (optional)</label>
          <InputText id="lineProject" v-model="addLineForm.project" />
        </div>
        <div class="budget-detail__field">
          <label for="lineCurrency">Currency Id (optional)</label>
          <InputText id="lineCurrency" v-model="addLineForm.currencyId" />
        </div>
      </div>
      <div class="budget-detail__row">
        <div class="budget-detail__field">
          <label for="lineCategory">Category</label>
          <Select id="lineCategory" v-model="addLineForm.category" :options="BUDGET_CATEGORIES" />
        </div>
        <div class="budget-detail__field">
          <label for="lineAmount">Amount</label>
          <InputNumber id="lineAmount" v-model="addLineForm.amount" mode="decimal" :minFractionDigits="2" />
        </div>
      </div>
      <p class="budget-detail__hint">
        Amount must be greater than zero - a reduction is expressed by revising the Amount downward in a new
        Version, never by a negative Line.
      </p>

      <template #footer>
        <Button label="Cancel" text @click="showAddLineDialog = false" />
        <Button
          label="Add" :loading="busy"
          :disabled="!addLineForm.accountId || !addLineForm.fiscalPeriodId || !addLineForm.amount"
          @click="addLine"
        />
      </template>
    </Dialog>

    <Dialog v-model:visible="showAllocateDialog" header="Bulk Allocate Budget Lines" modal :style="{ width: '68rem' }">
      <p class="budget-detail__hint">
        Bulk Allocation replaces this Draft Version's entire set of Lines in one call. Every Line is validated
        against exactly the same rules a single Add Line applies.
      </p>
      <div class="budget-detail__lines">
        <div v-for="(row, index) in allocateLines" :key="index" class="budget-detail__line-row">
          <Select
            v-model="row.accountId" :options="accountOptions" optionLabel="label" optionValue="value"
            filter placeholder="Account"
          />
          <Select
            v-model="row.fiscalPeriodId" :options="periodOptions" optionLabel="label" optionValue="value"
            filter placeholder="Fiscal Period"
          />
          <InputText v-model="row.departmentId" placeholder="Department Id" />
          <InputText v-model="row.costCenter" placeholder="Cost Center" />
          <InputText v-model="row.project" placeholder="Project" />
          <InputText v-model="row.currencyId" placeholder="Currency Id" />
          <Select v-model="row.category" :options="BUDGET_CATEGORIES" placeholder="Category" />
          <InputNumber v-model="row.amount" placeholder="Amount" mode="decimal" :minFractionDigits="2" />
          <Button icon="pi pi-trash" text severity="danger" @click="removeAllocationRow(index)" />
        </div>
      </div>
      <Button label="Add Row" icon="pi pi-plus" text size="small" @click="addAllocationRow" />

      <div class="budget-detail__totals">
        <span>Lines: {{ allocateLines.length }}</span>
        <span>Total Amount: {{ allocateTotal.toFixed(2) }}</span>
      </div>

      <template #footer>
        <Button label="Cancel" text @click="showAllocateDialog = false" />
        <Button label="Save Allocation" :loading="busy" @click="saveAllocation" />
      </template>
    </Dialog>

    <AttachmentPanel entity-type="Finance.BudgetDefinition" :entity-id="id" />
  </div>
</template>

<style scoped>
.budget-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.budget-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.budget-detail__error {
  color: var(--p-red-500, #e24c4c);
}
.budget-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin: 1rem 0;
  flex-wrap: wrap;
}
.budget-detail__section-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 1rem;
}
.budget-detail__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 40rem;
}
.budget-detail__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
}
.budget-detail__row {
  display: flex;
  gap: 0.75rem;
}
.budget-detail__row .budget-detail__field {
  flex: 1;
}
.budget-detail__lines {
  display: flex;
  flex-direction: column;
  gap: 0.5rem;
  margin-bottom: 0.5rem;
}
.budget-detail__line-row {
  display: grid;
  grid-template-columns: 2fr 1.5fr 1fr 1fr 1fr 1fr 1.2fr 1fr auto;
  gap: 0.5rem;
  align-items: center;
}
.budget-detail__totals {
  display: flex;
  gap: 1.5rem;
  align-items: center;
  margin: 1rem 0 0.25rem;
  font-weight: 600;
}
</style>
