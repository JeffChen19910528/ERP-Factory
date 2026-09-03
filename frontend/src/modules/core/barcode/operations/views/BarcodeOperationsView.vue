<script setup lang="ts">
import { reactive, ref } from 'vue'
import Button from 'primevue/button'
import InputText from 'primevue/inputtext'
import Select from 'primevue/select'
import Tag from 'primevue/tag'
import { useAuthStore } from '../../../../../stores/auth'
import { BARCODE_SYMBOLOGIES, type BarcodeSymbology } from '../../templates/types'
import { barcodeOperationsApi } from '../api'
import type { BarcodeValidationResultDto, GeneratedBarcodeDto, ParsedBarcodeDto } from '../types'

const auth = useAuthStore()

// Generate
const generateForm = reactive({ entityType: '', templateId: '', fieldValuesJson: '{"Code": "400638133393"}' })
const generateResult = ref<GeneratedBarcodeDto | null>(null)
const generateError = ref<string | null>(null)
const generating = ref(false)

async function generate() {
  generating.value = true
  generateError.value = null
  generateResult.value = null
  try {
    const fieldValues = JSON.parse(generateForm.fieldValuesJson || '{}')
    generateResult.value = await barcodeOperationsApi.generate({
      entityType: generateForm.entityType || null,
      templateId: generateForm.templateId || null,
      fieldValues
    })
  } catch {
    generateError.value = 'Generate failed - check the Template/Definition exists and Field Values is valid JSON.'
  } finally {
    generating.value = false
  }
}

// Parse
const parseForm = reactive({ rawValue: '4006381333931', symbology: 'Ean13' as BarcodeSymbology })
const parseResult = ref<ParsedBarcodeDto | null>(null)
const parseError = ref<string | null>(null)
const parsing = ref(false)

async function parse() {
  parsing.value = true
  parseError.value = null
  try {
    parseResult.value = await barcodeOperationsApi.parse({ rawValue: parseForm.rawValue, symbology: parseForm.symbology })
  } catch {
    parseError.value = 'Parse failed.'
  } finally {
    parsing.value = false
  }
}

// Validate
const validateForm = reactive({ rawValue: '4006381333931', symbology: 'Ean13' as BarcodeSymbology })
const validateResult = ref<BarcodeValidationResultDto | null>(null)
const validateError = ref<string | null>(null)
const validating = ref(false)

async function validate() {
  validating.value = true
  validateError.value = null
  try {
    validateResult.value = await barcodeOperationsApi.validate({ rawValue: validateForm.rawValue, symbology: validateForm.symbology })
  } catch {
    validateError.value = 'Validate failed.'
  } finally {
    validating.value = false
  }
}
</script>

<template>
  <div class="barcode-operations">
    <h1>Barcode Operations</h1>
    <p class="barcode-operations__hint">
      Generate/Parse/Validate are stateless - nothing here is persisted. This is the same public API any
      business module (Product, Warehouse, Bin, Lot, Batch, Serial, Shipment, Goods Receipt) will call to
      generate or read a barcode for its own entity.
    </p>

    <section v-if="auth.hasPermission('Barcode.Generate')" class="barcode-operations__section">
      <h2>Generate</h2>
      <div class="barcode-operations__row">
        <div class="barcode-operations__field">
          <label>Entity Type (optional if Template Id given)</label>
          <InputText v-model="generateForm.entityType" placeholder="e.g. MasterData.Product" />
        </div>
        <div class="barcode-operations__field">
          <label>Template Id (optional)</label>
          <InputText v-model="generateForm.templateId" />
        </div>
      </div>
      <div class="barcode-operations__field">
        <label>Field Values (JSON)</label>
        <InputText v-model="generateForm.fieldValuesJson" />
      </div>
      <Button label="Generate" :loading="generating" @click="generate" />
      <p v-if="generateError" class="barcode-operations__error">{{ generateError }}</p>
      <div v-if="generateResult" class="barcode-operations__result">
        <Tag :value="generateResult.symbology" />
        <p><strong>Raw Value:</strong> {{ generateResult.rawValue }}</p>
        <p><strong>Display Value:</strong> {{ generateResult.displayValue }}</p>
      </div>
    </section>

    <section v-if="auth.hasPermission('Barcode.Parse')" class="barcode-operations__section">
      <h2>Parse</h2>
      <div class="barcode-operations__row">
        <div class="barcode-operations__field">
          <label>Raw Value</label>
          <InputText v-model="parseForm.rawValue" />
        </div>
        <div class="barcode-operations__field">
          <label>Symbology</label>
          <Select v-model="parseForm.symbology" :options="BARCODE_SYMBOLOGIES" />
        </div>
      </div>
      <Button label="Parse" :loading="parsing" @click="parse" />
      <p v-if="parseError" class="barcode-operations__error">{{ parseError }}</p>
      <div v-if="parseResult" class="barcode-operations__result">
        <Tag :value="parseResult.isValid ? 'Valid' : 'Invalid'" :severity="parseResult.isValid ? 'success' : 'danger'" />
        <p v-for="(value, key) in parseResult.fields" :key="key"><strong>{{ key }}:</strong> {{ value }}</p>
        <p v-if="parseResult.errors.length">Errors: {{ parseResult.errors.join(', ') }}</p>
      </div>
    </section>

    <section v-if="auth.hasPermission('Barcode.Validate')" class="barcode-operations__section">
      <h2>Validate</h2>
      <div class="barcode-operations__row">
        <div class="barcode-operations__field">
          <label>Raw Value</label>
          <InputText v-model="validateForm.rawValue" />
        </div>
        <div class="barcode-operations__field">
          <label>Symbology</label>
          <Select v-model="validateForm.symbology" :options="BARCODE_SYMBOLOGIES" />
        </div>
      </div>
      <Button label="Validate" :loading="validating" @click="validate" />
      <p v-if="validateError" class="barcode-operations__error">{{ validateError }}</p>
      <div v-if="validateResult" class="barcode-operations__result">
        <Tag :value="validateResult.isValid ? 'Valid' : 'Invalid'" :severity="validateResult.isValid ? 'success' : 'danger'" />
        <p v-if="validateResult.errors.length">Errors: {{ validateResult.errors.join(', ') }}</p>
      </div>
    </section>
  </div>
</template>

<style scoped>
.barcode-operations__hint {
  color: var(--p-text-muted-color, #6b7280);
  max-width: 48rem;
  margin-bottom: 1.5rem;
}
.barcode-operations__section {
  margin-bottom: 2rem;
  padding-bottom: 1.5rem;
  border-bottom: 1px solid var(--p-surface-border, #ddd);
}
.barcode-operations__row {
  display: flex;
  gap: 0.75rem;
}
.barcode-operations__field {
  display: flex;
  flex-direction: column;
  gap: 0.25rem;
  margin-bottom: 0.75rem;
  flex: 1;
}
.barcode-operations__error {
  color: var(--p-red-500, #e24c4c);
}
.barcode-operations__result {
  margin-top: 0.75rem;
  padding: 0.75rem;
  background: var(--p-surface-100, #f5f5f5);
  border-radius: 6px;
}
</style>
