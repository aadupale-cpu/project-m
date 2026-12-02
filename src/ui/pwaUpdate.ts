import { registerSW } from 'virtual:pwa-register';
import { getString, type StringTable } from '../core/strings';

export interface PwaBannerHandle {
  element: HTMLElement;
}

export function createPwaUpdateBanner(
  strings: StringTable,
): PwaBannerHandle {
  const banner = document.createElement('div');
  banner.className = 'pwa-banner';
  banner.setAttribute('role', 'status');
  banner.hidden = true;

  const text = document.createElement('span');
  text.textContent = getString(strings, 'pwa.updateAvailable');

  const actions = document.createElement('div');
  actions.className = 'pwa-actions';

  const reloadBtn = document.createElement('button');
  reloadBtn.type = 'button';
  reloadBtn.className = 'btn btn-primary';
  reloadBtn.textContent = getString(strings, 'pwa.reloadNow');

  const dismissBtn = document.createElement('button');
  dismissBtn.type = 'button';
  dismissBtn.className = 'btn';
  dismissBtn.textContent = getString(strings, 'pwa.dismiss');

  actions.append(reloadBtn, dismissBtn);
  banner.append(text, actions);

  let triggerReload: ((reloadPage?: boolean) => Promise<void>) | null = null;

  reloadBtn.addEventListener('click', () => {
    void triggerReload?.(true);
  });

  dismissBtn.addEventListener('click', () => {
    banner.hidden = true;
  });

  if (import.meta.env.PROD) {
    triggerReload = registerSW({
      immediate: true,
      onNeedRefresh() {
        banner.hidden = false;
      },
      onOfflineReady() {
        // Offline cache is ready; title badge indicates offline readiness.
      },
    });
  }

  return { element: banner };
}
