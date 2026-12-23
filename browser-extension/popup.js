(() => {
  'use strict';

  const bridge = globalThis.JellyfinVlcBridge;
  const i18n = globalThis.JellyfinVlcBridgeI18n;
  const t = i18n.t;
  const status = document.getElementById('status');
  const title = document.getElementById('status-title');
  const detail = document.getElementById('status-detail');
  const retry = document.getElementById('retry');
  const download = document.getElementById('download');

  document.documentElement.lang = i18n.locale().split('-')[0] || 'en';
  document.getElementById('version').textContent =
    t('popupExtensionVersion', chrome.runtime.getManifest().version);
  document.getElementById('download').href = bridge.links.latestRelease;
  document.getElementById('download').textContent = t('popupDownload');
  const language = ['fr', 'es'].includes(document.documentElement.lang) ? document.documentElement.lang : 'en';
  document.getElementById('website').href = bridge.links.website + language + '/#help';
  document.getElementById('website').textContent = t('popupWebsite');
  document.getElementById('github').href = bridge.links.repository;
  document.getElementById('github').textContent = t('popupGithub');
  document.getElementById('support').href = bridge.links.support;
  document.getElementById('support').textContent = t('popupSupport');
  title.textContent = t('popupCheckingTitle');
  detail.textContent = t('popupCheckingDetail');
  retry.textContent = t('retry');
  download.hidden = true;

  for (const link of document.querySelectorAll('a')) {
    link.target = '_blank';
    link.rel = 'noopener noreferrer';
  }

  const guide = document.getElementById('guide');
  for (const [id, key] of Object.entries({
    'guide-title': 'guideTitle', 'guide-one': 'guideOne',
    'guide-two': 'guideTwo', 'guide-three': 'guideThree'
  })) document.getElementById(id).textContent = t(key);

  function row(id, value, state = '') {
    const field = document.getElementById(id);
    field.textContent = value;
    field.className = state;
  }

  function renderStatus(availability, info = {}) {
    const connected = availability === 'ready';
    const details = connected && typeof info.jellyfinConnected === 'boolean' && typeof info.vlcReady === 'boolean';
    const server = details && info.jellyfinConnected;
    const player = details && info.vlcReady;
    const needsConnection = info.configured === false || info.reconnect;
    const unknown = t('popupNotChecked');
    row('bridge-check', connected ? info.bridgeVersion || t('popupOK') :
      t(availability === 'missing' ? 'popupNotFound' : 'popupCheck'), connected ? 'good' : 'warn');
    row('server-check', !details ? unknown : server ? t('popupOK') :
      t(needsConnection ? 'popupConnect' : 'popupOffline'), !details ? '' : server ? 'good' : 'warn');
    row('player-check', !details ? unknown : t(player ? 'popupOK' : 'popupNotFound'),
      !details ? '' : player ? 'good' : 'warn');
    if (details && (!server || !player)) availability = 'attention';
    guide.open = availability !== 'ready';
    status.className = `status status--${availability}`;
    retry.disabled = false;
    retry.hidden = false;
    retry.textContent = t(connected ? 'popupRetest' : 'retry');
    download.hidden = availability !== 'missing';

    if (availability === 'ready') {
      title.textContent = t('popupReadyTitle');
      detail.textContent = t('popupReadyDetail');
      if (details) title.textContent = t('popupAllReady');
      else detail.textContent += ' ' + t('popupOlder');
    } else if (availability === 'attention') {
      title.textContent = t('popupCheck');
      detail.textContent = t(!server ? (needsConnection ? 'popupQuickConnect' : 'popupServerHelp') : 'popupPlayerHelp');
    } else if (availability === 'missing') {
      title.textContent = t('popupMissingTitle');
      detail.textContent = t('popupMissingDetail');
    } else {
      title.textContent = t('checkConnection');
      detail.textContent = t('bridgeCommunicationFailed');
    }
  }

  function checkStatus() {
    retry.disabled = true;
    download.hidden = true;
    status.className = 'status status--checking';
    for (const id of ['bridge-check', 'server-check', 'player-check']) row(id, t('checking'));
    title.textContent = t('popupCheckingTitle');
    detail.textContent = t('popupCheckingDetail');
    try {
      chrome.runtime.sendMessage({ type: 'popup-health' }, result => {
        renderStatus(chrome.runtime.lastError ? 'unavailable' : bridge.availabilityFromResult(result), result?.response);
      });
    } catch {
      renderStatus('unavailable');
    }
  }
  retry.addEventListener('click', checkStatus);
  checkStatus();
})();
