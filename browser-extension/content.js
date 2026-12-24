(() => {
  'use strict';

  const BUTTON_ID = 'jellyfin-vlc-bridge-button';
  const TOAST_ID = 'jellyfin-vlc-bridge-toast';
  const DIALOG_ID = 'jellyfin-vlc-bridge-dialog';
  const BRIDGE = globalThis.JellyfinVlcBridge;
  const t = globalThis.JellyfinVlcBridgeI18n.t;
  const ACTION_CONTAINERS = [
    '.detailPagePrimaryContainer .mainDetailButtons',
    '.detailPageContent .mainDetailButtons',
    '.mainDetailButtons',
    '.detailButtons'
  ];
  const PLAY_CONTROLS = [
    'button.btnResume',
    'button.btnPlay',
    'button[data-action="resume"]',
    'button[data-action="play"]'
  ].join(',');

  let scheduled = false;
  let activeItemId = null;
  let lastAvailabilityCheck = 0;
  let bridgeAvailability = 'checking';
  let bridgeVersion = null;
  let availabilityRequest = 0;
  let closeActiveDialog = null;

  function applyAvailability() {
    const button = document.getElementById(BUTTON_ID);
    if (!button || button.dataset.state === 'loading' || button.dataset.state === 'success') return;
    setButtonState(button, bridgeAvailability);
  }

  function isInvalidExtensionContext(error) {
    const message = typeof error === 'string' ? error : error?.message;
    return !globalThis.chrome?.runtime?.id || /extension context invalidated/i.test(message || '');
  }

  function showReloadNotice(button) {
    bridgeAvailability = 'reload';
    setButtonState(button, 'reload');
    showToast(t('extensionUpdatedToast'), 'warning');
  }

  function checkBridgeAvailability(force = false) {
    const now = Date.now();
    if (!force && now - lastAvailabilityCheck < 12000) return;
    lastAvailabilityCheck = now;
    const request = ++availabilityRequest;
    try {
      chrome.runtime.sendMessage({ type: 'status' }, result => {
        let runtimeError;
        try { runtimeError = chrome.runtime.lastError; } catch { runtimeError = true; }
        if (request !== availabilityRequest) return;
        if (!runtimeError && result?.ok) bridgeVersion = result.response?.bridgeVersion || null;
        bridgeAvailability = isInvalidExtensionContext(runtimeError)
          ? 'reload'
          : runtimeError ? 'unavailable' : BRIDGE.availabilityFromResult(result);
        applyAvailability();
      });
    } catch {
      bridgeAvailability = globalThis.chrome?.runtime?.id ? 'unavailable' : 'reload';
      applyAvailability();
    }
  }

  function getItemId() {
    const hash = location.hash || '';
    const query = hash.includes('?') ? hash.slice(hash.indexOf('?') + 1) : '';
    return new URLSearchParams(query).get('id') ||
      new URLSearchParams(location.search).get('id');
  }

  function isVisible(element) {
    return Boolean(element && element.isConnected && element.getClientRects().length);
  }

  function findPlayControl() {
    return Array.from(document.querySelectorAll(PLAY_CONTROLS)).find(isVisible) || null;
  }

  function findActionContainer(playControl) {
    for (const selector of ACTION_CONTAINERS) {
      const container = Array.from(document.querySelectorAll(selector)).find(isVisible);
      if (container) return container;
    }

    return playControl?.closest('.mainDetailButtons, .detailButtons') || playControl?.parentElement || null;
  }

  function iconMarkup() {
    return `
      <svg class="jellyfin-vlc-icon" viewBox="0 0 56 52" aria-hidden="true" focusable="false">
        <path d="M25 5Q28 1 31 5C38 13 48 32 52 43Q53 47 49 48Q28 51 7 48Q3 47 4 43C8 32 18 13 25 5Z" fill="#121324" stroke="#bb9dff" stroke-width="5.3"/>
        <path d="M26.6 16.8Q28 14.5 29.4 16.8L37 37H19Z" fill="#ff953e"/>
        <path d="M24.6 22H31.4L32.8 25.7H23.2ZM21.7 29.6H34.3L35.8 33.6H20.2Z" fill="#fff"/>
        <rect x="16.5" y="36.2" width="23" height="4.3" rx="1.8" fill="#ff8727"/>
      </svg>`;
  }

  function setButtonState(button, state) {
    const presentation = BRIDGE.buttonPresentation(state);
    button.dataset.state = state;
    button.disabled = presentation.disabled;
    button.title = state === 'ready' ? t('playOptionsHint') : presentation.title;
    button.setAttribute('aria-label', presentation.label);
    const label = button.querySelector('.jellyfin-vlc-label');
    if (!label) return;
    label.textContent = presentation.label;
  }

  function showToast(message, kind = 'success') {
    document.getElementById(TOAST_ID)?.remove();
    const toast = document.createElement('div');
    toast.id = TOAST_ID;
    toast.className = `jellyfin-vlc-toast jellyfin-vlc-toast--${kind}`;
    toast.setAttribute('role', 'status');
    toast.textContent = message;
    document.body.appendChild(toast);
    requestAnimationFrame(() => toast.classList.add('is-visible'));
    window.setTimeout(() => {
      toast.classList.remove('is-visible');
      window.setTimeout(() => toast.remove(), 220);
    }, kind === 'warning' ? 8500 : 3200);
  }

  function formatDuration(seconds) {
    return BRIDGE.formatDuration(seconds);
  }

  function scopeChoices(itemType) {
    return BRIDGE.scopeChoices(itemType);
  }

  function inspectItem(itemId, scope) {
    return new Promise((resolve, reject) => {
      try {
        chrome.runtime.sendMessage({ type: 'inspect', itemId, scope }, response => {
          let runtimeError;
          try { runtimeError = chrome.runtime.lastError; } catch { runtimeError = true; }
          if (runtimeError || !response?.ok || !response.inspection) {
            const error = new Error(runtimeError?.message || response?.error || t('previewUnavailable'));
            error.errorCode = runtimeError ? 'native_transport' : response?.errorCode;
            reject(error);
            return;
          }
          resolve(response.inspection);
        });
      } catch (error) {
        reject(error);
      }
    });
  }

  function loadPlaybackPreferences() {
    return new Promise(resolve => {
      try {
        chrome.runtime.sendMessage({ type: 'preferences-get' }, response => {
          let runtimeError;
          try { runtimeError = chrome.runtime.lastError; } catch { runtimeError = true; }
          resolve(runtimeError || !response?.ok
            ? { supported: false, preferences: BRIDGE.normalizePreferences() }
            : { supported: true, quickPlay: response.preferences?.quickPlay === true,
                preferences: BRIDGE.normalizePreferences(response.preferences) });
        });
      } catch {
        resolve({ supported: false, preferences: BRIDGE.normalizePreferences() });
      }
    });
  }

  function savePlaybackPreferences(preferences) {
    try {
      chrome.runtime.sendMessage({ type: 'preferences-save', ...preferences }, response => {
        let runtimeError;
        try { runtimeError = chrome.runtime.lastError; } catch { runtimeError = true; }
        if (runtimeError || !response?.ok)
          console.warn('Jellyfin VLC Bridge : préférences non enregistrées.', runtimeError?.message || response?.error);
      });
    } catch (error) {
      console.warn('Jellyfin VLC Bridge : préférences non enregistrées.', error);
    }
  }

  function createPlaybackDialog() {
    closeActiveDialog?.();
    const previousFocus = document.activeElement;
    const overlay = document.createElement('div');
    overlay.id = DIALOG_ID;
    overlay.className = 'jellyfin-vlc-dialog';
    overlay.innerHTML = `
      <section class="jellyfin-vlc-dialog__panel" role="dialog" aria-modal="true" aria-labelledby="jellyfin-vlc-dialog-title">
        <header class="jellyfin-vlc-dialog__header">
          <div>
            <span class="jellyfin-vlc-dialog__eyebrow">${iconMarkup()}Jellyfin VLC Bridge</span>
            <h2 id="jellyfin-vlc-dialog-title">${t('preparePlayback')}</h2>
          </div>
          <button class="jellyfin-vlc-dialog__close" type="button" aria-label="${t('close')}">×</button>
        </header>
        <div class="jellyfin-vlc-dialog__body">
          <p class="jellyfin-vlc-dialog__status" role="status">${t('loadingPlaylist')}</p>
          <fieldset class="jellyfin-vlc-dialog__section jellyfin-vlc-dialog__start" hidden>
            <legend>${t('startingPoint')}</legend>
            <label><input type="radio" name="jvb-start" value="resume"> <span class="jellyfin-vlc-resume-label">${t('resume')}</span></label>
            <label><input type="radio" name="jvb-start" value="restart"> ${t('playFromBeginning')}</label>
          </fieldset>
          <fieldset class="jellyfin-vlc-dialog__section jellyfin-vlc-dialog__scope" hidden>
            <legend>${t('itemsToPlay')}</legend>
            <div class="jellyfin-vlc-dialog__scope-options"></div>
          </fieldset>
          <fieldset class="jellyfin-vlc-dialog__section jellyfin-vlc-dialog__source" hidden>
            <legend>${t('mediaVersion')}</legend>
            <select class="jellyfin-vlc-dialog__source-select" aria-label="${t('mediaVersion')}"></select>
            <small>${t('mediaVersionHint')}</small>
          </fieldset>
          <div class="jellyfin-vlc-dialog__preview" hidden>
            <div class="jellyfin-vlc-dialog__summary"></div>
            <ol class="jellyfin-vlc-dialog__items"></ol>
          </div>
          <label class="jellyfin-vlc-dialog__remember" hidden>
            <input type="checkbox" class="jellyfin-vlc-dialog__remember-input">
            <span>
              <strong>${t('rememberChoices')}</strong>
              <small>${t('rememberChoicesHint')}</small>
            </span>
          </label>
        </div>
        <footer class="jellyfin-vlc-dialog__footer">
          <button class="emby-button jellyfin-vlc-dialog__cancel" type="button">${t('cancel')}</button>
          <button class="emby-button jellyfin-vlc-dialog__retry" type="button" hidden>${t('retry')}</button>
          <button class="emby-button jellyfin-vlc-dialog__launch" type="button" disabled>${t('launchInVlc')}</button>
        </footer>
      </section>`;
    document.body.appendChild(overlay);

    let closed = false;
    const close = () => {
      if (closed) return;
      closed = true;
      document.removeEventListener('keydown', onKeyDown);
      overlay.remove();
      if (closeActiveDialog === close) closeActiveDialog = null;
      if (previousFocus instanceof HTMLElement && previousFocus.isConnected) previousFocus.focus();
    };
    const onKeyDown = event => {
      if (event.key === 'Escape') close();
    };
    closeActiveDialog = close;
    overlay.querySelector('.jellyfin-vlc-dialog__close').addEventListener('click', close);
    overlay.querySelector('.jellyfin-vlc-dialog__cancel').addEventListener('click', close);
    overlay.addEventListener('click', event => {
      if (event.target === overlay) close();
    });
    document.addEventListener('keydown', onKeyDown);
    overlay.querySelector('.jellyfin-vlc-dialog__close').focus();
    return { overlay, close };
  }

  async function openPlaybackDialog(itemId, button, allowQuickPlay = false, previousError = null) {
    if (bridgeAvailability === 'reload') {
      location.reload();
      return;
    }
    if (bridgeAvailability !== 'ready') {
      handleUnavailableBridge(button);
      return;
    }

    if (button.disabled || closeActiveDialog || getItemId() !== itemId) return;
    const current = () => button.isConnected && getItemId() === itemId && activeItemId === itemId;
    setButtonState(button, 'loading');
    const loaded = await loadPlaybackPreferences();
    if (!current()) return;
    let prepared = null;
    let preparationError = previousError;
    if (allowQuickPlay && loaded.quickPlay) {
      try {
        let data = await inspectItem(itemId, 'auto');
        if (!current()) return;
        const scope = BRIDGE.preferredScope(loaded.preferences, data.itemType);
        if (scope !== scopeChoices(data.itemType)[0].value)
          data = await inspectItem(itemId, scope);
        if (!current()) return;
        const options = BRIDGE.quickPlayOptions(data, loaded.preferences, scope);
        if (options) {
          setButtonState(button, bridgeAvailability);
          playItem(itemId, button, options);
          return;
        }
        prepared = { data, scope };
      } catch (error) {
        preparationError = error;
      }
    }
    if (!current()) return;
    setButtonState(button, bridgeAvailability);
    const dialog = createPlaybackDialog();
    const status = dialog.overlay.querySelector('.jellyfin-vlc-dialog__status');
    const startSection = dialog.overlay.querySelector('.jellyfin-vlc-dialog__start');
    const scopeSection = dialog.overlay.querySelector('.jellyfin-vlc-dialog__scope');
    const scopeOptions = dialog.overlay.querySelector('.jellyfin-vlc-dialog__scope-options');
    const sourceSection = dialog.overlay.querySelector('.jellyfin-vlc-dialog__source');
    const sourceSelect = dialog.overlay.querySelector('.jellyfin-vlc-dialog__source-select');
    const preview = dialog.overlay.querySelector('.jellyfin-vlc-dialog__preview');
    const summary = dialog.overlay.querySelector('.jellyfin-vlc-dialog__summary');
    const items = dialog.overlay.querySelector('.jellyfin-vlc-dialog__items');
    const launch = dialog.overlay.querySelector('.jellyfin-vlc-dialog__launch');
    const retry = dialog.overlay.querySelector('.jellyfin-vlc-dialog__retry');
    const remember = dialog.overlay.querySelector('.jellyfin-vlc-dialog__remember');
    const rememberInput = dialog.overlay.querySelector('.jellyfin-vlc-dialog__remember-input');
    let selectedScope = 'auto';
    let selectedItemType = 'video';
    let selectedMediaSourceId = '';
    let selectedStartMode = null;
    let preferences = BRIDGE.normalizePreferences();
    let preferencesSupported = false;
    let rememberInitialized = false;
    let inspectionRequest = 0;
    let classicPlayback = false;
    let inspectionInitialized = false;

    const renderInspection = data => {
      classicPlayback = false;
      retry.hidden = true;
      status.setAttribute('role', 'status');
      const choices = scopeChoices(data.itemType);
      selectedItemType = String(data.itemType || 'video').toLowerCase();
      if (selectedScope === 'auto') selectedScope = BRIDGE.preferredScope(preferences, data.itemType);
      const chosen = choices.some(choice => choice.value === selectedScope) ? selectedScope : choices[0].value;
      selectedScope = chosen;

      dialog.overlay.querySelector('#jellyfin-vlc-dialog-title').textContent = data.title || t('preparePlayback');
      status.textContent = data.totalCount
        ? data.totalCount > 1 ? t('itemsReady', String(data.totalCount)) : t('itemReady')
        : t('noPlayableMedia');
      startSection.hidden = !data.totalCount || !data.hasResume;
      scopeSection.hidden = choices.length < 2;
      preview.hidden = !data.totalCount || (data.totalCount === 1 && choices.length === 1);
      remember.hidden = !data.totalCount || !preferencesSupported || (!data.hasResume && choices.length < 2);
      if (!rememberInitialized) {
        rememberInput.checked = preferences.rememberChoices;
        rememberInitialized = true;
      }

      const resume = dialog.overlay.querySelector('input[value="resume"]');
      const restart = dialog.overlay.querySelector('input[value="restart"]');
      const preferredStart = BRIDGE.preferredStartMode(preferences, data.hasResume, selectedStartMode);
      resume.disabled = !data.hasResume;
      resume.checked = preferredStart === 'resume';
      restart.checked = preferredStart === 'restart';
      dialog.overlay.querySelector('.jellyfin-vlc-resume-label').textContent = data.hasResume
        ? t('resumeAt', formatDuration(data.resumeSeconds))
        : t('noResume');

      scopeOptions.replaceChildren();
      for (const choice of choices) {
        const label = document.createElement('label');
        const radio = document.createElement('input');
        radio.type = 'radio';
        radio.name = 'jvb-scope';
        radio.value = choice.value;
        radio.checked = choice.value === selectedScope;
        label.append(radio, document.createTextNode(` ${choice.label}`));
        scopeOptions.appendChild(label);
      }

      const mediaSources = Array.isArray(data.mediaSources) ? data.mediaSources : [];
      const selectedStillExists = mediaSources.some(source => source.id === selectedMediaSourceId);
      if (!selectedStillExists) selectedMediaSourceId = mediaSources[0]?.id || '';
      sourceSelect.replaceChildren();
      for (const source of mediaSources) {
        const option = document.createElement('option');
        option.value = source.id;
        option.textContent = source.label;
        option.selected = source.id === selectedMediaSourceId;
        sourceSelect.appendChild(option);
      }
      sourceSection.hidden = mediaSources.length < 2;

      const duration = formatDuration(data.totalDurationSeconds);
      summary.textContent =
        t(data.totalCount > 1 ? 'mediasSummary' : 'mediaSummary', String(data.totalCount)) +
        (duration ? t('approximatelyDuration', duration) : '');
      items.replaceChildren();
      for (const item of (data.items || []).slice(0, 10)) {
        const row = document.createElement('li');
        const name = document.createElement('span');
        name.textContent = item.label;
        row.appendChild(name);
        if (item.resumeSeconds > 0) {
          const resumeAt = document.createElement('small');
          resumeAt.textContent = t('resumeAt', formatDuration(item.resumeSeconds));
          row.appendChild(resumeAt);
        }
        items.appendChild(row);
      }
      if (data.totalCount > 10) {
        const remainder = document.createElement('li');
        remainder.className = 'jellyfin-vlc-dialog__remainder';
        remainder.textContent = t('andOthers', String(data.totalCount - 10));
        items.appendChild(remainder);
      }
      launch.disabled = !data.totalCount;
      launch.textContent = data.totalCount > 1
        ? t('launchMediaCount', String(data.totalCount))
        : t('launchInVlc');
    };

    const showInspectionError = error => {
      if (isInvalidExtensionContext(error)) {
        dialog.close();
        showReloadNotice(button);
        return;
      }
      console.warn('Jellyfin VLC Bridge : aperçu indisponible.', error);
      startSection.hidden = scopeSection.hidden = sourceSection.hidden = preview.hidden = remember.hidden = true;
      classicPlayback = BRIDGE.canPlayWithoutPreview(error, bridgeVersion);
      status.setAttribute('role', 'alert');
      status.textContent = classicPlayback ? t('legacyPreviewUnavailable') : BRIDGE.requestErrorMessage(error);
      retry.hidden = false;
      launch.disabled = !classicPlayback;
      launch.textContent = t('launchInVlc');
    };

    const refresh = async scope => {
      const request = ++inspectionRequest;
      selectedScope = scope;
      launch.disabled = true;
      retry.hidden = true;
      status.setAttribute('role', 'status');
      status.textContent = t('refreshingPlaylist');
      try {
        const data = await inspectItem(itemId, scope);
        if (request !== inspectionRequest || !dialog.overlay.isConnected) return;
        renderInspection(data);
      } catch (error) {
        if (request !== inspectionRequest || !dialog.overlay.isConnected) return;
        showInspectionError(error);
      }
    };

    scopeOptions.addEventListener('change', event => {
      if (event.target instanceof HTMLInputElement && event.target.name === 'jvb-scope')
        refresh(event.target.value);
    });
    startSection.addEventListener('change', event => {
      if (event.target instanceof HTMLInputElement && event.target.name === 'jvb-start')
        selectedStartMode = event.target.value;
    });
    retry.addEventListener('click', () => inspectionInitialized ? refresh(selectedScope) : initialize());
    launch.addEventListener('click', event => {
      if (!event.isTrusted || launch.disabled || !current()) return;
      if (classicPlayback) {
        dialog.close();
        playItem(itemId, button);
        return;
      }
      const startMode = dialog.overlay.querySelector('input[name="jvb-start"]:checked')?.value || 'resume';
      if (preferencesSupported && !remember.hidden) {
        savePlaybackPreferences({
          rememberChoices: rememberInput.checked,
          startMode: startSection.hidden ? (preferences.startMode || 'resume') : startMode,
          itemType: selectedItemType,
          scope: selectedScope
        });
      }
      dialog.close();
      playItem(itemId, button, {
        scope: selectedScope,
        startMode,
        mediaSourceId: selectedMediaSourceId
      });
    });
    sourceSelect.addEventListener('change', () => {
      selectedMediaSourceId = sourceSelect.value;
    });

    const initialize = async () => {
      const request = ++inspectionRequest;
      launch.disabled = true;
      retry.hidden = true;
      status.setAttribute('role', 'status');
      status.textContent = t('loadingPlaylist');
      try {
        const data = await inspectItem(itemId, 'auto');
        const loadedPreferences = loaded;
        if (request !== inspectionRequest || !dialog.overlay.isConnected) return;
        preferencesSupported = loadedPreferences.supported;
        preferences = loadedPreferences.preferences;
        inspectionInitialized = true;
        const preferred = BRIDGE.preferredScope(preferences, data.itemType);
        selectedScope = preferred;
        const choices = scopeChoices(data.itemType);
        if (preferences.rememberChoices && preferred !== choices[0].value)
          await refresh(preferred);
        else renderInspection(data);
      } catch (error) {
        if (request !== inspectionRequest || !dialog.overlay.isConnected) return;
        showInspectionError(error);
      }
    };
    if (preparationError) showInspectionError(preparationError);
    else if (prepared) {
      preferencesSupported = loaded.supported;
      preferences = loaded.preferences;
      inspectionInitialized = true;
      selectedScope = prepared.scope;
      renderInspection(prepared.data);
    } else await initialize();
  }

  function openApplicationDownload(button) {
    bridgeAvailability = 'missing';
    setButtonState(button, 'missing');
    showToast(t('installBridgeToast'), 'warning');
    try {
      chrome.runtime.sendMessage({ type: 'open-download' }, () => void chrome.runtime.lastError);
    } catch {
      window.open(BRIDGE.links.latestRelease, '_blank', 'noopener,noreferrer');
    }
  }

  function handleUnavailableBridge(button) {
    if (bridgeAvailability === 'reload') {
      showReloadNotice(button);
    } else if (bridgeAvailability === 'missing') {
      openApplicationDownload(button);
    } else {
      setButtonState(button, 'unavailable');
      showToast(t('bridgeCommunicationFailed'), 'warning');
      checkBridgeAvailability(true);
    }
  }

  function playItem(itemId, button, options = {}) {
    if (button.dataset.state === 'loading' || button.dataset.state === 'success' || getItemId() !== itemId) return;
    if (bridgeAvailability !== 'ready') {
      handleUnavailableBridge(button);
      return;
    }
    setButtonState(button, 'loading');

    try {
      if (!globalThis.chrome?.runtime?.id) {
        showReloadNotice(button);
        return;
      }

      chrome.runtime.sendMessage({
        type: 'play',
        itemId,
        scope: options.scope || 'auto',
        startMode: options.startMode || 'resume',
        mediaSourceId: options.mediaSourceId || ''
      }, response => {
        let runtimeError;
        try {
          runtimeError = chrome.runtime.lastError;
        } catch {
          showReloadNotice(button);
          return;
        }

        if (!button.isConnected || getItemId() !== itemId) return;
        if (runtimeError || !response?.ok) {
          console.warn('Jellyfin VLC Bridge : communication directe indisponible.', runtimeError?.message || response?.error);
          if (isInvalidExtensionContext(runtimeError)) {
            showReloadNotice(button);
            return;
          }
          setButtonState(button, 'ready');
          const errorCode = runtimeError ? 'native_transport' : response?.errorCode;
          if (errorCode === 'native_missing' || errorCode === 'native_transport') {
            showToast(BRIDGE.requestErrorMessage({ errorCode }), 'warning');
            checkBridgeAvailability(true);
          } else {
            // Retry refreshes the choices. It must not launch VLC a second time.
            openPlaybackDialog(itemId, button, false, { errorCode });
          }
          return;
        }

        setButtonState(button, 'success');
        showToast(t('playbackStartedToast'));
        window.setTimeout(() => setButtonState(button, bridgeAvailability), 1800);
      });
    } catch (error) {
      console.warn('Jellyfin VLC Bridge : rechargez la page après une mise à jour de l’extension.', error);
      if (isInvalidExtensionContext(error)) showReloadNotice(button);
      else {
        setButtonState(button, 'ready');
        showToast(BRIDGE.requestErrorMessage(error), 'warning');
      }
    }
  }

  function createButton(itemId) {
    const button = document.createElement('button');
    button.id = BUTTON_ID;
    button.type = 'button';
    button.className = 'emby-button button-flat detailButton jellyfin-vlc-button';
    button.dataset.itemId = itemId;
    button.innerHTML = `${iconMarkup()}<span class="jellyfin-vlc-label"></span>`;
    setButtonState(button, bridgeAvailability);
    button.addEventListener('click', event => {
      // A script on the web page must never trigger automatic playback.
      if (event.isTrusted) openPlaybackDialog(itemId, button, !event.shiftKey);
    });
    return button;
  }

  function mountButton() {
    scheduled = false;
    checkBridgeAvailability();
    const itemId = getItemId();
    let button = document.getElementById(BUTTON_ID);

    if (activeItemId && (itemId !== activeItemId || !button)) closeActiveDialog?.();

    if (!itemId) {
      button?.remove();
      activeItemId = null;
      return;
    }

    const playControl = findPlayControl();
    if (!playControl) {
      closeActiveDialog?.();
      button?.remove();
      return;
    }

    const container = findActionContainer(playControl);
    if (!container) return;

    if (!button || activeItemId !== itemId) {
      button?.remove();
      button = createButton(itemId);
      activeItemId = itemId;
    }

    button.dataset.itemId = itemId;
    const isIntegrated = container.matches('.mainDetailButtons, .detailButtons');
    button.classList.toggle('jellyfin-vlc-button--floating', !isIntegrated);

    if (button.parentElement !== container) {
      const reference = playControl.parentElement === container ? playControl.nextSibling : null;
      container.insertBefore(button, reference);
    }
  }

  function scheduleMount() {
    if (scheduled) return;
    scheduled = true;
    window.setTimeout(mountButton, 120);
  }

  new MutationObserver(scheduleMount).observe(document.documentElement, { childList: true, subtree: true });
  window.addEventListener('hashchange', scheduleMount);
  window.addEventListener('popstate', scheduleMount);
  window.addEventListener('focus', () => checkBridgeAvailability(true));
  window.setInterval(() => { if (!document.hidden) checkBridgeAvailability(); }, 15000);
  checkBridgeAvailability(true);
  scheduleMount();
})();
