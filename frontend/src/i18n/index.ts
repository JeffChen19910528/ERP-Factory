/**
 * Minimal localization core - a reactive locale switch on top of the flat message-dictionary
 * scaffold (see locales/en.ts). `t(key)` is a plain function, not a composable, so existing call
 * sites (`t('salesOrder.listTitle')` in both <script> and templates) keep working unchanged; Vue's
 * render-effect tracking picks up the `locale` ref read inside `t()` regardless of where the
 * function is defined, so templates re-render on language switch without every view importing a
 * composable.
 */
import { ref, watch } from 'vue'
import en from './locales/en'
import zhTW from './locales/zh-TW'

export type Locale = 'en' | 'zh-TW'

const STORAGE_KEY = 'erp-factory.locale'

export const messages = {
  en,
  'zh-TW': zhTW
}

export const availableLocales: { code: Locale; label: string }[] = [
  { code: 'en', label: 'English' },
  { code: 'zh-TW', label: '繁體中文' }
]

function detectInitialLocale(): Locale {
  const stored = typeof localStorage !== 'undefined' ? localStorage.getItem(STORAGE_KEY) : null
  if (stored === 'en' || stored === 'zh-TW') return stored
  if (typeof navigator !== 'undefined' && navigator.language?.toLowerCase().startsWith('zh')) {
    return 'zh-TW'
  }
  return 'en'
}

export const locale = ref<Locale>(detectInitialLocale())

watch(
  locale,
  (value) => {
    if (typeof localStorage !== 'undefined') localStorage.setItem(STORAGE_KEY, value)
    if (typeof document !== 'undefined') document.documentElement.lang = value
  },
  { immediate: true }
)

export function setLocale(next: Locale): void {
  locale.value = next
}

/** Flat lookup - `t('salesOrder.listTitle')`. Falls back to the English value if the active
 * locale's dictionary is missing the key. */
export function t(key: string): string {
  const parts = key.split('.')
  // eslint-disable-next-line @typescript-eslint/no-explicit-any
  let node: any = messages[locale.value]
  for (const part of parts) {
    node = node?.[part]
  }
  if (typeof node === 'string') return node

  // eslint-disable-next-line @typescript-eslint/no-explicit-any
  let fallback: any = messages.en
  for (const part of parts) {
    fallback = fallback?.[part]
  }
  return typeof fallback === 'string' ? fallback : key
}
