<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Tag from 'primevue/tag'
import { cycleCountPlansApi } from '../api'
import type { CountSheetDto } from '../types'

const route = useRoute()
const countSheet = ref<CountSheetDto | null>(null)

const id = route.params.id as string

onMounted(async () => {
  countSheet.value = await cycleCountPlansApi.getCountSheet(id)
})
</script>

<template>
  <div v-if="countSheet" class="cycle-count-sheet">
    <h1>Count Sheet - {{ countSheet.code }}</h1>
    <dl class="cycle-count-sheet__meta">
      <dt>Warehouse</dt>
      <dd>{{ countSheet.warehouseId }}</dd>
      <dt>Plan Date</dt>
      <dd>{{ countSheet.planDate }}</dd>
    </dl>

    <p class="cycle-count-sheet__hint">A field-ready list to take into the warehouse for physical counting.</p>

    <DataTable :value="countSheet.lines">
      <Column field="productId" header="Product" />
      <Column field="lotNumber" header="Lot" />
      <Column field="batchNumber" header="Batch" />
      <Column field="status" header="Status">
        <template #body="{ data }">
          <Tag :value="data.status" />
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.cycle-count-sheet__meta {
  display: grid;
  grid-template-columns: max-content 1fr;
  gap: 0.25rem 1rem;
  margin: 1rem 0;
}
.cycle-count-sheet__hint {
  color: var(--p-text-muted-color, #6b7280);
  margin-bottom: 1rem;
}
</style>
