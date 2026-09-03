<script setup lang="ts">
import { reactive, ref } from 'vue'
import { useRouter } from 'vue-router'
import InputText from 'primevue/inputtext'
import Button from 'primevue/button'
import { costingApi } from '../api'

const router = useRouter()
const busy = ref(false)
const errorMessage = ref<string | null>(null)

const form = reactive({
  productId: '',
  warehouseId: ''
})

async function lookup() {
  busy.value = true
  errorMessage.value = null
  try {
    const policy = await costingApi.getPolicyByProductWarehouse(form.productId, form.warehouseId)
    router.push(`/inventory/costing/${policy.id}`)
  } catch (error) {
    errorMessage.value = 'No Costing Policy exists yet for this Product/Warehouse.'
  } finally {
    busy.value = false
  }
}
</script>

<template>
  <div class="costing-lookup">
    <div class="costing-lookup__header">
      <h1>Inventory Costing</h1>
      <Button label="New Costing Policy" icon="pi pi-plus" @click="router.push('/inventory/costing/new')" />
    </div>
    <p class="costing-lookup__hint">
      Look up the Costing Policy for a Product/Warehouse - Inventory Valuation, Cost Layers, Cost
      Recalculation, Inventory Value History and Cost Adjustments are all reached from there.
    </p>

    <div class="costing-lookup__field">
      <label for="productId">Product Id</label>
      <InputText id="productId" v-model="form.productId" />
    </div>
    <div class="costing-lookup__field">
      <label for="warehouseId">Warehouse Id</label>
      <InputText id="warehouseId" v-model="form.warehouseId" />
    </div>

    <p v-if="errorMessage" class="costing-lookup__error">{{ errorMessage }}</p>

    <div class="costing-lookup__actions">
      <Button label="Look Up" :loading="busy" @click="lookup" />
    </div>
  </div>
</template>

<style scoped>
.costing-lookup__header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 1rem;
}
.costing-lookup__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1rem;
}
.costing-lookup__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
  max-width: 24rem;
}
.costing-lookup__error {
  color: var(--p-red-500, #e24c4c);
}
.costing-lookup__actions {
  margin-top: 1rem;
}
</style>
