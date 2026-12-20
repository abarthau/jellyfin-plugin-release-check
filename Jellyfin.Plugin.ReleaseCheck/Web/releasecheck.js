/*
 * Release Check : bandeau « mise à jour disponible » du tableau de bord
 * et fenêtre des nouveautés traduites. Chargé sur toutes les pages de l'interface web.
 */
(function () {
    'use strict';

    if (window.ReleaseCheck) {
        return;
    }

    var STATUS_TTL = 10 * 60 * 1000;
    var DISMISS_KEY = 'releasecheck-dismissed';
    var BANNER_ID = 'releasecheck-banner';

    var I18N = {
        en: {
            available: 'Jellyfin {0} is available',
            installed: 'installed version: {0}',
            view: 'What\'s new',
            dismiss: 'Hide',
            title: 'What\'s new in Jellyfin',
            translated: 'Translated',
            original: 'Original',
            loading: 'Loading…',
            error: 'Unable to load the release notes.',
            translateError: 'Translation failed, showing the original text.',
            notTranslated: 'Translation is disabled: showing the original text.',
            translatedTo: 'Automatic translation ({0})',
            close: 'Close',
            upToDate: 'Jellyfin is up to date ({0}).',
            prerelease: 'pre-release',
            github: 'View on GitHub',
            empty: 'No release notes.'
        },
        fr: {
            available: 'Jellyfin {0} est disponible',
            installed: 'version installée : {0}',
            view: 'Voir les nouveautés',
            dismiss: 'Masquer',
            title: 'Nouveautés de Jellyfin',
            translated: 'Traduit',
            original: 'Original',
            loading: 'Chargement…',
            error: 'Impossible de charger les notes de version.',
            translateError: 'La traduction a échoué : texte original affiché.',
            notTranslated: 'Traduction désactivée : texte original affiché.',
            translatedTo: 'Traduction automatique ({0})',
            close: 'Fermer',
            upToDate: 'Jellyfin est à jour ({0}).',
            prerelease: 'version de test',
            github: 'Voir sur GitHub',
            empty: 'Aucune note de version.'
        },
        de: {
            available: 'Jellyfin {0} ist verfügbar',
            installed: 'installierte Version: {0}',
            view: 'Neuigkeiten anzeigen',
            dismiss: 'Ausblenden',
            title: 'Neuigkeiten in Jellyfin',
            translated: 'Übersetzt',
            original: 'Original',
            loading: 'Wird geladen…',
            error: 'Versionshinweise konnten nicht geladen werden.',
            translateError: 'Übersetzung fehlgeschlagen, Originaltext wird angezeigt.',
            notTranslated: 'Übersetzung deaktiviert: Originaltext wird angezeigt.',
            translatedTo: 'Automatische Übersetzung ({0})',
            close: 'Schließen',
            upToDate: 'Jellyfin ist aktuell ({0}).',
            prerelease: 'Vorabversion',
            github: 'Auf GitHub ansehen',
            empty: 'Keine Versionshinweise.'
        },
        es: {
            available: 'Jellyfin {0} está disponible',
            installed: 'versión instalada: {0}',
            view: 'Ver novedades',
            dismiss: 'Ocultar',
            title: 'Novedades de Jellyfin',
            translated: 'Traducido',
            original: 'Original',
            loading: 'Cargando…',
            error: 'No se pudieron cargar las notas de la versión.',
            translateError: 'La traducción falló: se muestra el texto original.',
            notTranslated: 'Traducción desactivada: se muestra el texto original.',
            translatedTo: 'Traducción automática ({0})',
            close: 'Cerrar',
            upToDate: 'Jellyfin está actualizado ({0}).',
            prerelease: 'versión preliminar',
            github: 'Ver en GitHub',
            empty: 'Sin notas de versión.'
        },
        it: {
            available: 'Jellyfin {0} è disponibile',
            installed: 'versione installata: {0}',
            view: 'Vedi le novità',
            dismiss: 'Nascondi',
            title: 'Novità di Jellyfin',
            translated: 'Tradotto',
            original: 'Originale',
            loading: 'Caricamento…',
            error: 'Impossibile caricare le note di rilascio.',
            translateError: 'Traduzione non riuscita: testo originale mostrato.',
            notTranslated: 'Traduzione disattivata: testo originale mostrato.',
            translatedTo: 'Traduzione automatica ({0})',
            close: 'Chiudi',
            upToDate: 'Jellyfin è aggiornato ({0}).',
            prerelease: 'versione di prova',
            github: 'Vedi su GitHub',
            empty: 'Nessuna nota di rilascio.'
        },
        pt: {
            available: 'Jellyfin {0} está disponível',
            installed: 'versão instalada: {0}',
            view: 'Ver novidades',
            dismiss: 'Ocultar',
            title: 'Novidades do Jellyfin',
            translated: 'Traduzido',
            original: 'Original',
            loading: 'Carregando…',
            error: 'Não foi possível carregar as notas da versão.',
            translateError: 'A tradução falhou: exibindo o texto original.',
            notTranslated: 'Tradução desativada: exibindo o texto original.',
            translatedTo: 'Tradução automática ({0})',
            close: 'Fechar',
            upToDate: 'O Jellyfin está atualizado ({0}).',
            prerelease: 'pré-lançamento',
            github: 'Ver no GitHub',
            empty: 'Sem notas da versão.'
        },
        nl: {
            available: 'Jellyfin {0} is beschikbaar',
            installed: 'geïnstalleerde versie: {0}',
            view: 'Nieuw in deze versie',
            dismiss: 'Verbergen',
            title: 'Nieuw in Jellyfin',
            translated: 'Vertaald',
            original: 'Origineel',
            loading: 'Laden…',
            error: 'Kan de release-opmerkingen niet laden.',
            translateError: 'Vertaling mislukt: originele tekst wordt getoond.',
            notTranslated: 'Vertaling uitgeschakeld: originele tekst wordt getoond.',
            translatedTo: 'Automatische vertaling ({0})',
            close: 'Sluiten',
            upToDate: 'Jellyfin is up-to-date ({0}).',
            prerelease: 'testversie',
            github: 'Bekijken op GitHub',
            empty: 'Geen release-opmerkingen.'
        }
    };

    // Codes d'émojis GitHub les plus courants dans les notes de version.
    var EMOJI = {
        rocket: '🚀', tada: '🎉', bug: '🐛', sparkles: '✨', warning: '⚠️', zap: '⚡', lock: '🔒',
        memo: '📝', wrench: '🔧', hammer: '🔨', package: '📦', fire: '🔥', boom: '💥', star: '⭐',
        heart: '❤️', art: '🎨', chart_with_upwards_trend: '📈', arrow_up: '⬆️', white_check_mark: '✅'
    };

    var statusCache = null;
    var statusTime = 0;
    var statusPromise = null;
    var adminCache = {};

    // ---- Langue -------------------------------------------------------------

    /** Langue de l'interface choisie par l'utilisateur dans Jellyfin. */
    function language() {
        var client = window.ApiClient;
        try {
            var userId = client && client.getCurrentUserId && client.getCurrentUserId();
            var saved = userId && window.localStorage.getItem(userId + '-language');
            if (saved) {
                return saved;
            }
        } catch (e) { /* stockage indisponible */ }
        return document.documentElement.getAttribute('lang') || navigator.language || 'en';
    }

    function t(key) {
        var lang = language().toLowerCase();
        var dict = I18N[lang.split('-')[0]] || I18N.en;
        var text = dict[key] || I18N.en[key] || key;
        for (var i = 1; i < arguments.length; i++) {
            text = text.replace('{' + (i - 1) + '}', arguments[i]);
        }
        return text;
    }

    function formatDate(value) {
        if (!value) {
            return '';
        }
        try {
            return new Date(value).toLocaleDateString(language(), { year: 'numeric', month: 'long', day: 'numeric' });
        } catch (e) {
            return new Date(value).toLocaleDateString();
        }
    }

    // ---- API ----------------------------------------------------------------

    function getJson(path) {
        var client = window.ApiClient;
        if (!client) {
            return Promise.reject(new Error('ApiClient'));
        }
        return client.getJSON(client.getUrl(path));
    }

    function isAdmin() {
        var client = window.ApiClient;
        var userId = client && client.getCurrentUserId && client.getCurrentUserId();
        if (!userId) {
            return Promise.resolve(false);
        }
        if (!(userId in adminCache)) {
            adminCache[userId] = client.getCurrentUser().then(function (user) {
                return !!(user && user.Policy && user.Policy.IsAdministrator);
            }, function () {
                delete adminCache[userId];
                return false;
            });
        }
        return adminCache[userId];
    }

    function getStatus(force) {
        if (!force && statusCache && Date.now() - statusTime < STATUS_TTL) {
            return Promise.resolve(statusCache);
        }
        if (!statusPromise) {
            statusPromise = getJson('ReleaseCheck/Status').then(function (status) {
                statusCache = status;
                statusTime = Date.now();
                statusPromise = null;
                return status;
            }, function (err) {
                statusPromise = null;
                throw err;
            });
        }
        return statusPromise;
    }

    function checkNow() {
        var client = window.ApiClient;
        return client.ajax({ type: 'POST', url: client.getUrl('ReleaseCheck/Check'), dataType: 'json' }).then(function (status) {
            statusCache = status;
            statusTime = Date.now();
            return status;
        });
    }

    function getChangelog(tag) {
        return getJson('ReleaseCheck/Changelog?tag=' + encodeURIComponent(tag) + '&lang=' + encodeURIComponent(language()));
    }

    // ---- Markdown -----------------------------------------------------------

    function escapeHtml(text) {
        return String(text).replace(/[&<>"']/g, function (c) {
            return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', '\'': '&#39;' }[c];
        });
    }

    function safeUrl(url) {
        return /^https?:\/\//i.test(url) ? url : '#';
    }

    function shortUrl(url) {
        var m = /^https:\/\/github\.com\/[^/]+\/[^/]+\/(?:pull|issues)\/(\d+)\/?$/.exec(url);
        return m ? '#' + m[1] : url;
    }

    function link(url, label) {
        return '<a href="' + escapeHtml(safeUrl(url)) + '" target="_blank" rel="noopener noreferrer">' + label + '</a>';
    }

    function inline(text) {
        var slots = [];
        function keep(html) {
            slots.push(html);
            return '\u0000' + (slots.length - 1) + '\u0000';
        }

        text = text.replace(/`([^`]+)`/g, function (m, code) {
            return keep('<code>' + escapeHtml(code) + '</code>');
        });
        text = text.replace(/!?\[([^\]]+)\]\(([^)\s]+)\)/g, function (m, label, url) {
            return keep(link(url, escapeHtml(label)));
        });
        text = text.replace(/<?(https?:\/\/[^\s<>)]+)>?/g, function (m, url) {
            return keep(link(url, escapeHtml(shortUrl(url))));
        });
        text = text.replace(/(^|[^\w])@([\w-]+(?:\[bot\])?)/g, function (m, before, user) {
            return before + keep(link('https://github.com/' + user.replace('[bot]', ''), '@' + escapeHtml(user)));
        });

        text = escapeHtml(text)
            .replace(/:([a-z_]+):/g, function (m, name) {
                return EMOJI[name] || m;
            })
            .replace(/\*\*\s*([^*]+?)\s*\*\*/g, '<strong>$1</strong>')
            .replace(/__([^_]+)__/g, '<strong>$1</strong>')
            .replace(/(^|[^*\w])\*([^*\s][^*]*)\*/g, '$1<em>$2</em>')
            .replace(/~~([^~]+)~~/g, '<del>$1</del>');

        return text.replace(/\u0000(\d+)\u0000/g, function (m, i) {
            return slots[+i];
        });
    }

    /** Convertit le Markdown des notes de version GitHub en HTML (sous-ensemble courant). */
    function renderMarkdown(markdown) {
        var lines = String(markdown || '').replace(/\r\n/g, '\n').split('\n');
        var html = [];
        var paragraph = [];
        var lists = [];
        var inCode = false;
        var code = [];

        function closeParagraph() {
            if (paragraph.length) {
                html.push('<p>' + inline(paragraph.join(' ')) + '</p>');
                paragraph = [];
            }
        }
        function closeLists(level) {
            while (lists.length > level) {
                html.push('</li></' + lists.pop().tag + '>');
            }
        }

        lines.forEach(function (line) {
            if (/^\s*(```|~~~)/.test(line)) {
                if (inCode) {
                    html.push('<pre><code>' + escapeHtml(code.join('\n')) + '</code></pre>');
                    code = [];
                } else {
                    closeParagraph();
                    closeLists(0);
                }
                inCode = !inCode;
                return;
            }
            if (inCode) {
                code.push(line);
                return;
            }

            var m;
            if (!line.trim()) {
                closeParagraph();
                return;
            }
            if ((m = /^\s*(#{1,6})\s+(.*?)\s*#*\s*$/.exec(line))) {
                closeParagraph();
                closeLists(0);
                var level = Math.min(m[1].length + 2, 6);
                html.push('<h' + level + '>' + inline(m[2]) + '</h' + level + '>');
                return;
            }
            if (/^\s*([-*_])(\s*\1){2,}\s*$/.test(line)) {
                closeParagraph();
                closeLists(0);
                html.push('<hr>');
                return;
            }
            if ((m = /^\s*>\s?(.*)$/.exec(line))) {
                closeParagraph();
                closeLists(0);
                html.push('<blockquote>' + inline(m[1]) + '</blockquote>');
                return;
            }
            if ((m = /^(\s*)([-*+]|\d+[.)])\s+(?:\[([ xX])\]\s+)?(.*)$/.exec(line))) {
                closeParagraph();
                var depth = Math.floor(m[1].replace(/\t/g, '    ').length / 2) + 1;
                var tag = /\d/.test(m[2]) ? 'ol' : 'ul';
                if (depth > lists.length + 1) {
                    depth = lists.length + 1;
                }
                // Une liste numérotée qui suit une liste à puces (ou l'inverse) en commence une nouvelle.
                if (depth <= lists.length && lists[depth - 1].tag !== tag) {
                    closeLists(depth - 1);
                }
                if (depth > lists.length) {
                    html.push('<' + tag + '><li>');
                    lists.push({ tag: tag });
                } else {
                    closeLists(depth);
                    html.push('</li><li>');
                }
                var box = m[3] ? (m[3] === ' ' ? '☐ ' : '☑ ') : '';
                html.push(box + inline(m[4]));
                return;
            }
            if (lists.length && /^\s+\S/.test(line)) {
                html.push(' ' + inline(line.trim()));
                return;
            }
            closeLists(0);
            paragraph.push(line.trim());
        });

        if (inCode) {
            html.push('<pre><code>' + escapeHtml(code.join('\n')) + '</code></pre>');
        }
        closeParagraph();
        closeLists(0);
        return html.join('');
    }

    // ---- Styles -------------------------------------------------------------

    function addStyles() {
        if (document.getElementById('releasecheck-style')) {
            return;
        }
        var style = document.createElement('style');
        style.id = 'releasecheck-style';
        style.textContent = [
            '#' + BANNER_ID + '{display:flex;align-items:center;gap:1em;flex-wrap:wrap;margin:1em 0;padding:.9em 1.2em;border-radius:.4em;',
            'background:rgba(0,164,220,.14);border-left:4px solid var(--theme-primary-color,#00a4dc);color:inherit;font-size:1em;box-sizing:border-box}',
            '#' + BANNER_ID + '.releasecheck-floating{position:fixed;right:1.5em;bottom:1.5em;z-index:999;max-width:32em;background:#202020ee;box-shadow:0 4px 20px rgba(0,0,0,.5)}',
            '#' + BANNER_ID + ' .releasecheck-icon{font-size:1.8em;color:var(--theme-primary-color,#00a4dc)}',
            '#' + BANNER_ID + ' .releasecheck-text{flex:1;min-width:12em}',
            '#' + BANNER_ID + ' .releasecheck-text b{display:block;font-size:1.1em}',
            '#' + BANNER_ID + ' .releasecheck-text span{opacity:.75}',
            '.releasecheck-btn{cursor:pointer;border:0;border-radius:.3em;padding:.6em 1.1em;font:inherit;color:#fff;background:var(--theme-primary-color,#00a4dc)}',
            '.releasecheck-btn.releasecheck-secondary{background:rgba(255,255,255,.12)}',
            '.releasecheck-btn:hover{filter:brightness(1.15)}',
            '.releasecheck-overlay{position:fixed;inset:0;z-index:10000;background:rgba(0,0,0,.65);display:flex;align-items:center;justify-content:center;padding:1em}',
            '.releasecheck-dialog{background:#1c1c1c;color:#eee;border-radius:.5em;width:100%;max-width:56em;max-height:92vh;display:flex;flex-direction:column;box-shadow:0 10px 40px rgba(0,0,0,.6)}',
            '.releasecheck-head{display:flex;align-items:center;gap:1em;padding:1em 1.3em;border-bottom:1px solid rgba(255,255,255,.1)}',
            '.releasecheck-head h2{margin:0;flex:1;font-size:1.3em}',
            '.releasecheck-body{overflow:auto;padding:.5em 1.3em 1.3em}',
            '.releasecheck-release{border-bottom:1px solid rgba(255,255,255,.08);padding:.4em 0}',
            '.releasecheck-release>summary{cursor:pointer;padding:.6em 0;font-size:1.15em;font-weight:600;list-style-position:outside}',
            '.releasecheck-release>summary small{font-weight:normal;opacity:.65;margin-left:.6em}',
            '.releasecheck-tools{display:flex;gap:.5em;align-items:center;flex-wrap:wrap;margin:.3em 0 .8em;font-size:.9em}',
            '.releasecheck-tools .releasecheck-note{opacity:.65;flex:1}',
            '.releasecheck-tools a{color:var(--theme-primary-color,#00a4dc)}',
            '.releasecheck-toggle{cursor:pointer;border:1px solid rgba(255,255,255,.25);background:none;color:inherit;padding:.3em .8em;border-radius:1em;font:inherit}',
            '.releasecheck-toggle.active{background:var(--theme-primary-color,#00a4dc);border-color:transparent;color:#fff}',
            '.releasecheck-md{line-height:1.55}',
            '.releasecheck-md a{color:var(--theme-primary-color,#00a4dc)}',
            '.releasecheck-md code{background:rgba(255,255,255,.1);padding:.1em .35em;border-radius:.25em;font-size:.9em}',
            '.releasecheck-md pre{background:rgba(255,255,255,.07);padding:.8em;border-radius:.3em;overflow:auto}',
            '.releasecheck-md pre code{background:none;padding:0}',
            '.releasecheck-md blockquote{margin:.5em 0;padding-left:1em;border-left:3px solid rgba(255,255,255,.25);opacity:.85}',
            '.releasecheck-md li{margin:.2em 0}',
            '.releasecheck-md h3,.releasecheck-md h4,.releasecheck-md h5{margin:1.1em 0 .4em}',
            '.releasecheck-error{color:#ff8a80}'
        ].join('');
        document.head.appendChild(style);
    }

    // ---- Fenêtre des nouveautés ---------------------------------------------

    function element(tag, className, text) {
        var el = document.createElement(tag);
        if (className) {
            el.className = className;
        }
        if (text !== undefined) {
            el.textContent = text;
        }
        return el;
    }

    function loadRelease(details, release) {
        if (details.getAttribute('data-loaded')) {
            return;
        }
        details.setAttribute('data-loaded', '1');
        fillChangelog(details, release.Tag).catch(function () {
            details.removeAttribute('data-loaded');
        });
    }

    /** Ajoute à « target » les notes de la version « tag » : traduites, avec bascule vers l'original. */
    function fillChangelog(target, tag) {
        var tools = element('div', 'releasecheck-tools');
        var content = element('div', 'releasecheck-md', t('loading'));
        target.appendChild(tools);
        target.appendChild(content);

        return getChangelog(tag).then(function (log) {
            var showTranslated = log.Translated;
            var note = element('span', 'releasecheck-note');
            if (log.Error) {
                note.textContent = t('translateError');
                note.classList.add('releasecheck-error');
            } else if (log.Translated) {
                note.textContent = t('translatedTo', log.Language);
            } else if (log.Language.split('-')[0].toLowerCase() !== 'en') {
                note.textContent = t('notTranslated');
            }
            tools.appendChild(note);

            function render() {
                var text = showTranslated ? log.Text : log.Original;
                content.innerHTML = text.trim() ? renderMarkdown(text) : '<p>' + escapeHtml(t('empty')) + '</p>';
                if (buttons) {
                    buttons[0].classList.toggle('active', showTranslated);
                    buttons[1].classList.toggle('active', !showTranslated);
                }
            }

            var buttons = null;
            if (log.Translated) {
                buttons = [element('button', 'releasecheck-toggle', t('translated')), element('button', 'releasecheck-toggle', t('original'))];
                buttons.forEach(function (button, i) {
                    button.type = 'button';
                    button.addEventListener('click', function () {
                        showTranslated = i === 0;
                        render();
                    });
                    tools.appendChild(button);
                });
            }

            if (log.Url) {
                var a = element('a', null, t('github'));
                a.href = safeUrl(log.Url);
                a.target = '_blank';
                a.rel = 'noopener noreferrer';
                tools.appendChild(a);
            }
            render();
        }, function (err) {
            content.textContent = t('error');
            content.classList.add('releasecheck-error');
            throw err;
        });
    }

    /** Affiche les notes d'une version dans un élément de la page (page de configuration). */
    function showChangelog(target, tag) {
        addStyles();
        target.textContent = '';
        return fillChangelog(target, tag).catch(function () { /* message déjà affiché */ });
    }

    /** Ouvre la fenêtre des nouveautés de toutes les versions plus récentes que le serveur. */
    function openChangelog() {
        addStyles();
        var overlay = element('div', 'releasecheck-overlay');
        var dialog = element('div', 'releasecheck-dialog');
        var head = element('div', 'releasecheck-head');
        var body = element('div', 'releasecheck-body', t('loading'));
        var close = element('button', 'releasecheck-btn releasecheck-secondary', t('close'));
        close.type = 'button';

        head.appendChild(element('h2', null, t('title')));
        head.appendChild(close);
        dialog.appendChild(head);
        dialog.appendChild(body);
        overlay.appendChild(dialog);
        document.body.appendChild(overlay);

        function onKey(e) {
            if (e.key === 'Escape') {
                hide();
            }
        }
        function hide() {
            document.removeEventListener('keydown', onKey);
            overlay.remove();
        }
        close.addEventListener('click', hide);
        overlay.addEventListener('click', function (e) {
            if (e.target === overlay) {
                hide();
            }
        });
        document.addEventListener('keydown', onKey);

        getStatus(false).then(function (status) {
            body.textContent = '';
            if (!status.NewReleases.length) {
                body.appendChild(element('p', null, t('upToDate', status.CurrentVersion)));
                return;
            }
            body.appendChild(element('p', 'releasecheck-note', t('installed', status.CurrentVersion)));
            status.NewReleases.forEach(function (release, index) {
                var details = element('details', 'releasecheck-release');
                var summary = element('summary', null, release.Version);
                var extra = formatDate(release.PublishedAt) + (release.PreRelease ? ' · ' + t('prerelease') : '');
                summary.appendChild(element('small', null, extra));
                details.appendChild(summary);
                details.addEventListener('toggle', function () {
                    if (details.open) {
                        loadRelease(details, release);
                    }
                });
                body.appendChild(details);
                if (index === 0) {
                    details.open = true;
                }
            });
        }, function () {
            body.textContent = t('error');
            body.classList.add('releasecheck-error');
        });
    }

    // ---- Bandeau du tableau de bord -----------------------------------------

    function onDashboardHome() {
        var hash = window.location.hash || '';
        var path = window.location.pathname || '';
        return /^#!?\/dashboard(\.html)?\/?(\?|$)/i.test(hash) || /\/dashboard\/?$/i.test(path);
    }

    function findContainer() {
        var selectors = [
            '.mainAnimatedPage:not(.hide) .content-primary',
            '#dashboardPage:not(.hide) .content-primary',
            '.page:not(.hide) .content-primary',
            'main .MuiContainer-root',
            'main'
        ];
        for (var i = 0; i < selectors.length; i++) {
            var el = document.querySelector(selectors[i]);
            if (el && el.offsetParent !== null) {
                return el;
            }
        }
        return null;
    }

    function buildBanner(status) {
        var banner = element('div');
        banner.id = BANNER_ID;
        banner.setAttribute('data-version', status.LatestVersion);

        var icon = element('span', 'material-icons releasecheck-icon', 'system_update');
        icon.setAttribute('aria-hidden', 'true');
        var text = element('div', 'releasecheck-text');
        text.appendChild(element('b', null, t('available', status.LatestVersion)));
        text.appendChild(element('span', null, t('installed', status.CurrentVersion)));

        var view = element('button', 'releasecheck-btn', t('view'));
        view.type = 'button';
        view.addEventListener('click', openChangelog);

        var dismiss = element('button', 'releasecheck-btn releasecheck-secondary', t('dismiss'));
        dismiss.type = 'button';
        dismiss.addEventListener('click', function () {
            try {
                window.localStorage.setItem(DISMISS_KEY, status.LatestVersion);
            } catch (e) { /* stockage indisponible */ }
            banner.remove();
        });

        banner.appendChild(icon);
        banner.appendChild(text);
        banner.appendChild(view);
        banner.appendChild(dismiss);
        return banner;
    }

    function dismissed(version) {
        try {
            return window.localStorage.getItem(DISMISS_KEY) === version;
        } catch (e) {
            return false;
        }
    }

    var busy = false;

    function update() {
        var existing = document.getElementById(BANNER_ID);
        if (!onDashboardHome()) {
            if (existing) {
                existing.remove();
            }
            return;
        }
        if (busy || (existing && existing.offsetParent !== null)) {
            return;
        }

        busy = true;
        isAdmin().then(function (admin) {
            return admin ? getStatus(false) : null;
        }).then(function (status) {
            busy = false;
            var current = document.getElementById(BANNER_ID);
            if (current && current.offsetParent === null) {
                current.remove();
                current = null;
            }
            if (current || !status || !status.ShowBanner || !status.UpdateAvailable || dismissed(status.LatestVersion) || !onDashboardHome()) {
                return;
            }
            addStyles();
            var banner = buildBanner(status);
            var container = findContainer();
            if (container) {
                container.insertBefore(banner, container.firstChild);
            } else {
                banner.classList.add('releasecheck-floating');
                document.body.appendChild(banner);
            }
        }, function () {
            busy = false;
        });
    }

    window.ReleaseCheck = {
        open: openChangelog,
        showChangelog: showChangelog,
        formatDate: formatDate,
        getStatus: getStatus,
        checkNow: checkNow,
        renderMarkdown: renderMarkdown,
        language: language,
        t: t
    };

    // L'interface est une application d'une seule page : on surveille les changements de vue.
    window.addEventListener('hashchange', update);
    window.addEventListener('popstate', update);
    document.addEventListener('viewshow', update);
    setInterval(update, 2000);
    update();
})();
