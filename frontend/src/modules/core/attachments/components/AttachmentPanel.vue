<script setup lang="ts">
/**
 * Reusable, embeddable attachment list + upload/download/delete widget. Any module's Detail view embeds
 * this against its own EntityType/EntityId (e.g. `<AttachmentPanel entityType="Purchase.Rfq"
 * :entityId="rfq.id" />`) instead of building its own upload plumbing - the first shared upload widget in
 * this frontend (see AttachmentPanel's api client, attachmentsApi, for the backend contract).
 * Permission-aware buttons only hide actions the current user lacks - the server is the actual authority
 * (see stores/auth.ts's own doc comment).
 */
import { onMounted, ref } from 'vue'
import FileUpload from 'primevue/fileupload'
import DataTable from 'primevue/datatable'
import Column from 'primevue/column'
import Button from 'primevue/button'
import Message from 'primevue/message'
import { useAuthStore } from '../../../../stores/auth'
import { t } from '../../../../i18n/en'
import { attachmentsApi } from '../api'
import type { AttachmentDto } from '../types'

const props = defineProps<{
  entityType: string
  entityId: string
}>()

const auth = useAuthStore()
const canUpload = auth.hasPermission('Attachment.File.Upload')
const canDownload = auth.hasPermission('Attachment.File.Download')
const canDelete = auth.hasPermission('Attachment.File.Delete')

const attachments = ref<AttachmentDto[]>([])
const busy = ref(false)
const errorMessage = ref<string | null>(null)

async function loadAttachments() {
  busy.value = true
  errorMessage.value = null
  try {
    const result = await attachmentsApi.listByEntity(props.entityType, props.entityId)
    attachments.value = result.items
  } catch (error) {
    errorMessage.value = extractErrorMessage(error)
  } finally {
    busy.value = false
  }
}

async function onUpload(event: { files: File | File[] }) {
  const file = Array.isArray(event.files) ? event.files[0] : event.files
  if (!file) {
    return
  }

  busy.value = true
  errorMessage.value = null
  try {
    await attachmentsApi.upload(props.entityType, props.entityId, file)
    await loadAttachments()
  } catch (error) {
    errorMessage.value = extractErrorMessage(error)
  } finally {
    busy.value = false
  }
}

async function onUploadVersion(attachmentId: string, event: { files: File | File[] }) {
  const file = Array.isArray(event.files) ? event.files[0] : event.files
  if (!file) {
    return
  }

  busy.value = true
  errorMessage.value = null
  try {
    await attachmentsApi.uploadVersion(attachmentId, file)
    await loadAttachments()
  } catch (error) {
    errorMessage.value = extractErrorMessage(error)
  } finally {
    busy.value = false
  }
}

/** Returns a per-row uploader callback bound to one attachment id - keeps the template's @uploader binding free of an inline typed arrow function (Vue's template compiler cannot parse those). */
function uploaderFor(attachmentId: string) {
  return (event: { files: File | File[] }) => onUploadVersion(attachmentId, event)
}

async function onDownload(attachment: AttachmentDto) {
  errorMessage.value = null
  try {
    const blob = await attachmentsApi.download(attachment.id)
    const url = URL.createObjectURL(blob)
    const link = document.createElement('a')
    link.href = url
    link.download = attachment.fileName
    link.click()
    URL.revokeObjectURL(url)
  } catch (error) {
    errorMessage.value = extractErrorMessage(error)
  }
}

async function onDelete(attachment: AttachmentDto) {
  busy.value = true
  errorMessage.value = null
  try {
    await attachmentsApi.remove(attachment.id)
    await loadAttachments()
  } catch (error) {
    errorMessage.value = extractErrorMessage(error)
  } finally {
    busy.value = false
  }
}

function extractErrorMessage(error: unknown): string {
  const axiosError = error as { response?: { data?: { message?: string } } }
  return axiosError.response?.data?.message ?? 'An unexpected error occurred.'
}

onMounted(loadAttachments)
</script>

<template>
  <div class="attachment-panel">
    <h3>{{ t('attachment.title') }}</h3>

    <Message v-if="errorMessage" severity="error" :closable="false">{{ errorMessage }}</Message>

    <FileUpload
      v-if="canUpload"
      mode="basic"
      :auto="true"
      :multiple="false"
      :customUpload="true"
      :chooseLabel="t('attachment.uploadFile')"
      @uploader="onUpload"
      :disabled="busy"
    />

    <DataTable :value="attachments" dataKey="id" :loading="busy">
      <Column field="fileName" :header="t('attachment.fileName')" />
      <Column :header="t('attachment.version')">
        <template #body="{ data }">v{{ data.currentVersionNumber }}</template>
      </Column>
      <Column :header="t('attachment.size')">
        <template #body="{ data }">{{ Math.ceil(data.sizeBytes / 1024) }} KB</template>
      </Column>
      <Column field="createdAt" :header="t('attachment.uploaded')" />
      <Column :header="t('attachment.actions')">
        <template #body="{ data }">
          <div class="row-actions">
            <Button v-if="canDownload" icon="pi pi-download" text @click="onDownload(data)" :aria-label="t('attachment.download')" />
            <FileUpload
              v-if="canUpload"
              mode="basic"
              :auto="true"
              :multiple="false"
              :customUpload="true"
              :chooseLabel="t('attachment.newVersion')"
              chooseIcon="pi pi-plus"
              @uploader="uploaderFor(data.id)"
              :disabled="busy"
            />
            <Button v-if="canDelete" icon="pi pi-trash" text severity="danger" @click="onDelete(data)" :aria-label="t('attachment.delete')" />
          </div>
        </template>
      </Column>
    </DataTable>
  </div>
</template>

<style scoped>
.attachment-panel {
  margin-top: 1rem;
}
.row-actions {
  display: flex;
  align-items: center;
  gap: 0.5rem;
}
</style>
