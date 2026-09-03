<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { useRoute } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Tag from 'primevue/tag'
import InputNumber from 'primevue/inputnumber'
import InputText from 'primevue/inputtext'
import Dialog from 'primevue/dialog'
import { costingApi } from '../api'
import { useAuthStore } from '../../../../stores/auth'
import type {
  CostAdjustmentDto,
  CostingPolicyDto,
  CostLayerDto,
  InventoryValuationDto,
  InventoryValueHistoryEntryDto
} from '../types'

const route = useRoute()
const auth = useAuthStore()
const id = route.params.id as string

const policy = ref<CostingPolicyDto | null>(null)
const valuation = ref<InventoryValuationDto | null>(null)
const layers = ref<CostLayerDto[]>([])
const history = ref<InventoryValueHistoryEntryDto[]>([])
const adjustments = ref<CostAdjustmentDto[]>([])
const busy = ref(false)

const showAdjustmentDialog = ref(false)
const adjustmentForm = reactive({ amount: 0, reason: '' })

const showStandardCostDialog = ref(false)
const standardCostForm = reactive({ standardCost: 0 })

async function load() {
  policy.value = await costingApi.getPolicyById(id)
  const { productId, warehouseId } = policy.value
  const [valuationResult, layersResult, historyResult, adjustmentsResult] = await Promise.all([
    costingApi.getValuation(productId, warehouseId),
    costingApi.getLayers(productId, warehouseId),
    costingApi.getValueHistory(productId, warehouseId),
    costingApi.searchAdjustments(productId, warehouseId)
  ])
  valuation.value = valuationResult
  layers.value = layersResult
  history.value = historyResult
  adjustments.value = adjustmentsResult
}

async function recalculate() {
  busy.value = true
  try {
    await costingApi.recalculate(id)
    await load()
  } finally {
    busy.value = false
  }
}

function openStandardCostDialog() {
  standardCostForm.standardCost = policy.value?.standardCost ?? 0
  showStandardCostDialog.value = true
}

async function saveStandardCost() {
  busy.value = true
  try {
    await costingApi.updateStandardCost(id, { standardCost: standardCostForm.standardCost })
    showStandardCostDialog.value = false
    await load()
  } finally {
    busy.value = false
  }
}

function openAdjustmentDialog() {
  adjustmentForm.amount = 0
  adjustmentForm.reason = ''
  showAdjustmentDialog.value = true
}

async function saveAdjustment() {
  if (!policy.value) return
  busy.value = true
  try {
    await costingApi.createAdjustment({
      productId: policy.value.productId,
      warehouseId: policy.value.warehouseId,
      amount: adjustmentForm.amount,
      reason: adjustmentForm.reason,
      adjustedAt: new Date().toISOString()
    })
    showAdjustmentDialog.value = false
    await load()
  } finally {
    busy.value = false
  }
}

const isStandard = computed(() => policy.value?.method === 'Standard')

onMounted(load)
</script>

<template>
  <div v-if="policy" class="costing-detail">
    <div class="costing-detail__header">
      <h1>Costing Policy</h1>
      <Tag :value="policy.method" />
    </div>

    <dl class="costing-detail__meta">
      <dt>Product</dt>
      <dd>{{ policy.productId }}</dd>
      <dt>Warehouse</dt>
      <dd>{{ policy.warehouseId }}</dd>
      <dt>Standard Cost</dt>
      <dd>{{ policy.standardCost ?? '-' }}</dd>
      <dt>Last Recalculated At</dt>
      <dd>{{ policy.lastRecalculatedAt ?? 'Never' }}</dd>
    </dl>

    <div class="costing-detail__actions">
      <Button
        v-if="!isStandard && auth.hasPermission('Inventory.Costing.Recalculate')"
        label="Recalculate Cost"
        icon="pi pi-refresh"
        :loading="busy"
        @click="recalculate"
      />
      <Button
        v-if="isStandard && auth.hasPermission('Inventory.Costing.Update')"
        label="Update Standard Cost"
        severity="secondary"
        :loading="busy"
        @click="openStandardCostDialog"
      />
      <Button
        v-if="auth.hasPermission('Inventory.Costing.Adjust')"
        label="Record Cost Adjustment"
        severity="warn"
        :loading="busy"
        @click="openAdjustmentDialog"
      />
    </div>

    <h2>Inventory Valuation</h2>
    <p class="costing-detail__hint">
      Standard Cost is computed live from the current on-hand quantity; Fifo/Average read the last Cost
      Recalculation's own snapshot.
    </p>
    <dl v-if="valuation" class="costing-detail__meta">
      <dt>On Hand Quantity</dt>
      <dd>{{ valuation.onHandQuantity }}</dd>
      <dt>Average Cost</dt>
      <dd>{{ valuation.averageCost }}</dd>
      <dt>Total Value</dt>
      <dd>{{ valuation.totalValue }}</dd>
    </dl>

    <h2>Cost Layers</h2>
    <p class="costing-detail__hint">Only meaningful for Fifo - each surviving, partially-or-fully-unconsumed receipt layer, oldest first.</p>
    <DataTable :value="layers">
      <Column field="receivedDate" header="Received" />
      <Column field="lotNumber" header="Lot" />
      <Column field="quantity" header="Original Qty" />
      <Column field="remainingQuantity" header="Remaining Qty" />
      <Column field="unitCost" header="Unit Cost" />
      <Column field="referenceType" header="Source" />
    </DataTable>

    <h2>Inventory Value History</h2>
    <p class="costing-detail__hint">A read-time replay of Inventory Transaction history - not a separately stored ledger.</p>
    <DataTable :value="history">
      <Column field="transactionDate" header="Date" />
      <Column field="transactionType" header="Type" />
      <Column field="direction" header="Direction" />
      <Column field="quantity" header="Quantity" />
      <Column field="unitCost" header="Unit Cost" />
      <Column field="runningOnHandQuantity" header="Running On Hand" />
      <Column field="runningTotalValue" header="Running Value" />
    </DataTable>

    <h2>Cost Adjustments</h2>
    <p class="costing-detail__hint">Immutable, additive manual corrections - never an edit to a computed value.</p>
    <DataTable :value="adjustments">
      <Column field="adjustedAt" header="Date" />
      <Column field="amount" header="Amount" />
      <Column field="reason" header="Reason" />
    </DataTable>

    <Dialog v-model:visible="showStandardCostDialog" header="Update Standard Cost" modal>
      <div class="costing-detail__field">
        <label for="standardCost">Standard Cost</label>
        <InputNumber id="standardCost" v-model="standardCostForm.standardCost" mode="decimal" :minFractionDigits="2" :maxFractionDigits="6" />
      </div>
      <template #footer>
        <Button label="Save" :loading="busy" @click="saveStandardCost" />
      </template>
    </Dialog>

    <Dialog v-model:visible="showAdjustmentDialog" header="Record Cost Adjustment" modal>
      <div class="costing-detail__field">
        <label for="amount">Amount</label>
        <InputNumber id="amount" v-model="adjustmentForm.amount" mode="decimal" :minFractionDigits="2" :maxFractionDigits="6" />
      </div>
      <div class="costing-detail__field">
        <label for="reason">Reason</label>
        <InputText id="reason" v-model="adjustmentForm.reason" />
      </div>
      <template #footer>
        <Button label="Save" :loading="busy" @click="saveAdjustment" />
      </template>
    </Dialog>
  </div>
</template>

<style scoped>
.costing-detail__header {
  display: flex;
  align-items: center;
  gap: 1rem;
}
.costing-detail__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.costing-detail__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
}
.costing-detail__actions {
  display: flex;
  gap: 0.5rem;
  margin: 1rem 0;
  flex-wrap: wrap;
}
.costing-detail__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
  min-width: 20rem;
}
</style>
