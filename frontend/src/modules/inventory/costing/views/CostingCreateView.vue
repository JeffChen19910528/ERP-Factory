<script setup lang="ts">
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import InputText from 'primevue/inputtext'
import InputNumber from 'primevue/inputnumber'
import Dropdown from 'primevue/dropdown'
import Button from 'primevue/button'
import { costingApi } from '../api'
import type { CreateCostingPolicyRequest } from '../types'

const router = useRouter()
const saving = ref(false)
const errorMessage = ref<string | null>(null)

const methods = ['Fifo', 'Average', 'Standard']

const form = reactive({
  productId: '',
  warehouseId: '',
  method: 'Fifo',
  standardCost: null as number | null
})

async function save() {
  saving.value = true
  errorMessage.value = null
  try {
    const request: CreateCostingPolicyRequest = {
      productId: form.productId,
      warehouseId: form.warehouseId,
      method: form.method,
      standardCost: form.method === 'Standard' ? form.standardCost : null
    }
    const id = await costingApi.createPolicy(request)
    router.push(`/inventory/costing/${id}`)
  } catch (error) {
    errorMessage.value = 'Failed to create Costing Policy. The Product/Warehouse must exist, a Standard Cost is required for Standard method, and only one Costing Policy may exist per Product/Warehouse.'
  } finally {
    saving.value = false
  }
}
</script>

<template>
  <div class="costing-create">
    <h1>New Costing Policy</h1>
    <p class="costing-create__hint">
      Chooses which Costing Method applies to a Product/Warehouse - Fifo and Average are computed by
      Cost Recalculation replaying Inventory Transaction history; Standard is a manually-chosen target cost.
    </p>

    <div class="costing-create__field">
      <label for="productId">Product Id</label>
      <InputText id="productId" v-model="form.productId" />
    </div>
    <div class="costing-create__field">
      <label for="warehouseId">Warehouse Id</label>
      <InputText id="warehouseId" v-model="form.warehouseId" />
    </div>
    <div class="costing-create__field">
      <label for="method">Costing Method</label>
      <Dropdown id="method" v-model="form.method" :options="methods" />
    </div>
    <div v-if="form.method === 'Standard'" class="costing-create__field">
      <label for="standardCost">Standard Cost</label>
      <InputNumber id="standardCost" v-model="form.standardCost" mode="decimal" :minFractionDigits="2" :maxFractionDigits="6" />
    </div>

    <p v-if="errorMessage" class="costing-create__error">{{ errorMessage }}</p>

    <div class="costing-create__actions">
      <Button label="Save" :loading="saving" @click="save" />
    </div>
  </div>
</template>

<style scoped>
.costing-create__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1rem;
}
.costing-create__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
  max-width: 24rem;
}
.costing-create__error {
  color: var(--p-red-500, #e24c4c);
}
.costing-create__actions {
  margin-top: 1rem;
}
</style>
