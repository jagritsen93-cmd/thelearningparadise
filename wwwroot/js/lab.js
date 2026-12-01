// Virtual lab workspace: editor, live preview and tests.
// Configuration comes from #labApp data attributes and the hidden #labStarter textarea,
// so there are no Razor expressions in this file.
(() => {
    const root = document.getElementById('labApp');
    if (!root) return; // not a lab page

    const editor = document.getElementById('codeEditor');
    const preview = document.getElementById('preview');
    const lines = document.getElementById('lineNumbers');
    const savedCode = document.getElementById('savedCode');
    const outputMode = document.getElementById('outputMode');
    const runButton = document.getElementById('runCode');
    const testButton = document.getElementById('testCode');
    const resetButton = document.getElementById('resetCode');
    const expandButton = document.getElementById('expandPreview');
    const liveToggle = document.getElementById('liveToggle');
    const liveToggleWrap = document.getElementById('liveToggleWrap');
    const language = root.dataset.language || '';
    const labTitle = root.dataset.title || '';

    // Reset must restore the lab's ORIGINAL starter code. (The editor itself is pre-filled with the learner's
    // last saved attempt, so reading its value at load time would make Reset restore saved work instead.)
    const starterBox = document.getElementById('labStarter');
    const starter = starterBox ? starterBox.value : editor.value;

    const lower = language.toLowerCase();
    const isPython = lower.includes('python');
    const isSql = lower.includes('sql');
    const isWeb = !isPython && !isSql;

    const PYODIDE_URL = 'https://cdn.jsdelivr.net/pyodide/v0.27.7/full/';
    const SQLJS_URL = 'https://cdnjs.cloudflare.com/ajax/libs/sql.js/1.13.0/';
    const PYTHON_LOAD_TIMEOUT_MS = 60000;
    const SQL_LOAD_TIMEOUT_MS = 30000;

    let pyEngine = null;   // in-flight / finished engine download (discarded only if it FAILS, never because it is slow)
    let sqlEngine = null;
    let runId = 0;         // every run gets a number; results from superseded runs are ignored
    let liveTimer = null;

    function updateEditorMeta() {
        const count = Math.max(1, editor.value.split(/\r?\n/).length);
        lines.textContent = Array.from({length: count}, (_, i) => i + 1).join('\n');
        savedCode.value = editor.value;
    }

    function escapeText(value) {
        return String(value).replace(/[&<>]/g, c => ({'&':'&amp;','<':'&lt;','>':'&gt;'}[c]));
    }

    // Buttons are NEVER disabled: a slow or stuck engine download must not lock Run / Tests / Reset.
    function setStatus(text, busy = false) {
        runButton.classList.toggle('is-busy', busy);
        runButton.textContent = busy ? 'Running…' : '▶ Run code';
        outputMode.textContent = text;
    }

    function showOutput(title, body, error = false) {
        const bg = error ? '#fff7f7' : '#ffffff';
        const fg = error ? '#9f3030' : '#18304f';
        const accent = error ? '#b33f3f' : '#075fe8';
        preview.srcdoc = `<!doctype html><html><head><meta charset="utf-8"><style>body{margin:0;padding:22px;background:${bg};color:${fg};font:14px/1.7 system-ui,-apple-system,sans-serif}h2{font-size:12px;letter-spacing:.08em;text-transform:uppercase;color:${accent};margin:0 0 12px}pre{white-space:pre-wrap;font:13px/1.7 ui-monospace,SFMono-Regular,Consolas,monospace;margin:0}</style></head><body><h2>${escapeText(title)}</h2><pre>${escapeText(body)}</pre></body></html>`;
    }

    function createWebPreview(code) {
        let html = code.trim();
        if (!html) html = '<!doctype html><html><body><h1>Start coding</h1></body></html>';
        if (!/<!doctype|<html[\s>]/i.test(html)) {
            html = `<!doctype html><html><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"></head><body>${html}</body></html>`;
        }

        const bridge = `<script>(function(){
            const send=(type,message)=>parent.postMessage({source:'tlp-lab',type,message:String(message)},'*');
            const originalLog=console.log, originalWarn=console.warn, originalError=console.error;
            const panel=document.createElement('div');
            panel.id='__tlp_console';
            panel.style.cssText='position:fixed;left:12px;right:12px;bottom:12px;max-height:150px;overflow:auto;padding:10px 12px;border-radius:10px;background:#101827;color:#dbe8f7;font:12px/1.5 ui-monospace,SFMono-Regular,Consolas,monospace;box-shadow:0 8px 24px rgba(0,0,0,.18);z-index:2147483647;display:none';
            document.addEventListener('DOMContentLoaded',()=>document.body.appendChild(panel));
            const write=(kind,args)=>{const line=document.createElement('div');line.textContent='['+kind+'] '+args.map(String).join(' ');panel.style.display='block';panel.appendChild(line);panel.scrollTop=panel.scrollHeight;};
            console.log=(...a)=>{send('log',a.join(' '));write('log',a);originalLog(...a)};
            console.warn=(...a)=>{send('warn',a.join(' '));write('warn',a);originalWarn(...a)};
            console.error=(...a)=>{send('error',a.join(' '));write('error',a);originalError(...a)};
            window.addEventListener('error',e=>{send('error',e.message+' (line '+e.lineno+')');write('error',[e.message+' (line '+e.lineno+')'])});
            window.addEventListener('unhandledrejection',e=>{send('error',e.reason||'Unhandled promise rejection');write('error',[e.reason||'Unhandled promise rejection'])});
            window.addEventListener('message',e=>{
                const d=e.data;
                if(!d||d.source!=='tlp-parent'||d.type!=='inspect') return;
                const reply=()=>{
                    const q=s=>!!document.querySelector(s);
                    const clone=document.body?document.body.cloneNode(true):null;
                    if(clone){clone.querySelectorAll('#__tlp_console,script,style').forEach(n=>n.remove());}
                    parent.postMessage({source:'tlp-lab',type:'inspect',id:d.id,snapshot:{
                        hasBody:!!document.body,
                        text:clone?(clone.textContent||'').replace(/\\s+/g,' ').trim():'',
                        button:q('button,input[type=button],input[type=submit]'),
                        field:q('button,input,select'),
                        count:!!document.getElementById('count'),
                        feedback:q('[id*=answer],[id*=feedback],output,p')
                    }},'*');
                };
                if(document.readyState==='loading') document.addEventListener('DOMContentLoaded',reply); else reply();
            });
            send('ready','Preview loaded successfully');
        })();<\/script>`;

        if (/<\/head>/i.test(html)) return html.replace(/<\/head>/i, () => bridge + '</head>');
        if (/<body[^>]*>/i.test(html)) return html.replace(/(<body[^>]*>)/i, match => match + bridge);
        return html + bridge;
    }

    function showWeb(code) {
        preview.srcdoc = createWebPreview(code);
    }

    function withTimeout(promise, ms, message) {
        let timer;
        const timeout = new Promise((_, reject) => { timer = setTimeout(() => reject(new Error(message)), ms); });
        return Promise.race([promise, timeout]).finally(() => clearTimeout(timer));
    }

    function loadScript(src) {
        return new Promise((resolve, reject) => {
            const script = document.createElement('script');
            script.src = src;
            script.async = true;
            script.onload = resolve;
            script.onerror = () => { script.remove(); reject(new Error('Could not download ' + src)); };
            document.head.appendChild(script);
        });
    }

    function loadPy() {
        if (!pyEngine) {
            pyEngine = (async () => {
                if (!window.loadPyodide) await loadScript(PYODIDE_URL + 'pyodide.js');
                return window.loadPyodide({indexURL: PYODIDE_URL});
            })();
            pyEngine.catch(() => { pyEngine = null; }); // a failed download is retried on the next Run
        }
        return withTimeout(pyEngine, PYTHON_LOAD_TIMEOUT_MS, 'The Python engine is taking too long to download.');
    }

    function loadSql() {
        if (!sqlEngine) {
            sqlEngine = (async () => {
                if (!window.initSqlJs) await loadScript(SQLJS_URL + 'sql-wasm.js');
                return window.initSqlJs({locateFile: f => SQLJS_URL + f});
            })();
            sqlEngine.catch(() => { sqlEngine = null; });
        }
        return withTimeout(sqlEngine, SQL_LOAD_TIMEOUT_MS, 'The SQL engine is taking too long to download.');
    }

    function evalBasic(expression, variables) {
        let expr = expression.trim().replace(/;$/, '');
        for (const [key, value] of Object.entries(variables)) {
            expr = expr.replace(new RegExp('\\b' + key + '\\b', 'g'), JSON.stringify(value));
        }
        if (/^['"`].*['"`]$/.test(expr)) return expr.slice(1, -1);
        if (/^[0-9+\-*/(). %]+$/.test(expr)) {
            try { return Function('return (' + expr + ')')(); } catch (_) {}
        }
        return expr;
    }

    function pythonLite(code) {
        const variables = {};
        const output = [];
        for (const raw of code.split(/\r?\n/)) {
            const line = raw.trim();
            if (!line || line.startsWith('#')) continue;
            let match = line.match(/^([A-Za-z_]\w*)\s*=\s*(.+)$/);
            if (match) { variables[match[1]] = evalBasic(match[2], variables); continue; }
            match = line.match(/^print\((.*)\)$/);
            if (match) {
                const parts = []; let current = ''; let quote = null;
                for (let i=0;i<match[1].length;i++) {
                    const ch = match[1][i];
                    if ((ch === '"' || ch === "'") && match[1][i-1] !== '\\') quote = quote === ch ? null : (quote || ch);
                    if (ch === ',' && !quote) { parts.push(current); current=''; } else current += ch;
                }
                parts.push(current);
                output.push(parts.map(x => evalBasic(x, variables)).join(' '));
                continue;
            }
            if (/^print\s+/.test(line)) { output.push(evalBasic(line.replace(/^print\s+/, ''), variables)); continue; }
            if (/^input\s*\(/.test(line)) throw new Error('input() needs interactive keyboard input and is not supported by the fallback engine. Run again after the full Python engine loads.');
            throw new Error('Fallback Python supports beginner variables, arithmetic and print(). The full Python engine is still loading or unavailable.');
        }
        return output.join('\n') || 'Program finished with no output.';
    }

    async function runPython() {
        let py;
        try {
            py = await loadPy();
        } catch (loadError) {
            // Only an engine that failed to LOAD falls back to the built-in mini interpreter.
            try { return '[Basic mode: the full Python engine could not load]\n' + pythonLite(editor.value); }
            catch (fallbackError) {
                throw new Error(loadError.message + '\n\nThis program needs the full Python engine. Check your internet connection, then press Run again.\n(' + fallbackError.message + ')');
            }
        }

        const out = [];
        const err = [];
        // Pyodide hands over one line at a time WITHOUT its newline, so lines must be joined explicitly.
        py.setStdout({batched: text => out.push(text)});
        py.setStderr({batched: text => err.push(text)});

        const scope = py.globals.get('dict')(); // fresh namespace: nothing leaks over from the previous run
        try {
            await py.runPythonAsync(editor.value, {globals: scope});
        } catch (pythonError) {
            // The learner's own mistake: show the real Python error (end of the traceback), never a fallback result.
            const traceback = String((pythonError && pythonError.message) || pythonError).trim().split('\n').slice(-6).join('\n');
            throw new Error((out.length ? out.join('\n') + '\n\n' : '') + traceback);
        } finally {
            if (scope.destroy) scope.destroy();
        }
        const all = out.concat(err).join('\n').trim();
        return all || 'Program finished with no output.';
    }

    async function runSql() {
        const SQL = await loadSql();
        const database = new SQL.Database();
        database.run(`CREATE TABLE Courses(Id INTEGER,Title TEXT,Category TEXT,Price REAL);
            INSERT INTO Courses VALUES(1,'Python Fundamentals','Programming',0),(2,'Web Development','Web',0),(3,'SQL Mastery','Database',1500),(4,'UI Design','Design',0);
            CREATE TABLE Students(Id INTEGER,Name TEXT,CourseId INTEGER,Score REAL);
            INSERT INTO Students VALUES(1,'Asha',1,82),(2,'Rohan',1,67),(3,'Mina',2,91),(4,'Kabir',2,76),(5,'Sita',3,88);`);
        try {
            const results = database.exec(editor.value);
            if (!results.length) return 'Query executed successfully. No rows were returned.';
            return results.map(result => result.columns.join(' | ') + '\n' + result.values.map(row => row.join(' | ')).join('\n')).join('\n\n');
        } finally {
            database.close();
        }
    }

    async function runCode() {
        const myRun = ++runId;
        const current = () => myRun === runId;
        clearTimeout(liveTimer);
        updateEditorMeta();
        let ticker = null;
        try {
            if (isWeb) {
                showWeb(editor.value);
                outputMode.textContent = 'Live preview';
                return;
            }
            const name = isSql ? 'SQL' : 'Python';
            const started = Date.now();
            setStatus(isSql ? 'Running SQL…' : 'Starting Python…', true);
            showOutput(name.toUpperCase(), isSql
                ? 'Executing your query…'
                : 'Starting Python engine…\nThe first run downloads the engine and can take a while on a slow connection. You can keep editing; Run, Tests and Reset stay available.');
            ticker = setInterval(() => {
                if (current()) outputMode.textContent = (isSql ? 'Running SQL… ' : 'Starting Python… ') + Math.round((Date.now() - started) / 1000) + 's';
            }, 1000);
            const result = isSql ? await runSql() : await runPython();
            if (!current()) return;
            showOutput(name.toUpperCase() + (isSql ? ' RESULT' : ' OUTPUT'), result);
            setStatus(name + (isSql ? ' result' : ' output'));
        } catch (error) {
            if (!current()) return;
            showOutput(isPython ? 'PYTHON ERROR' : isSql ? 'SQL ERROR' : 'PREVIEW ERROR', error.message || String(error), true);
            setStatus(isPython ? 'Python error' : isSql ? 'SQL error' : 'Preview error');
        } finally {
            clearInterval(ticker);
            if (current()) { runButton.classList.remove('is-busy'); runButton.textContent = '▶ Run code'; }
        }
    }

    // The preview is sandboxed WITHOUT allow-same-origin (so student code can never touch this page),
    // which means preview.contentDocument is always null. Tests therefore ask the preview to
    // describe itself through postMessage instead of reading its DOM directly.
    let inspectSeq = 0;
    const inspectWaiters = new Map();

    function inspectPreview(timeoutMs = 3000) {
        return new Promise(resolve => {
            const id = ++inspectSeq;
            const timer = setTimeout(() => { inspectWaiters.delete(id); resolve(null); }, timeoutMs);
            inspectWaiters.set(id, snapshot => { clearTimeout(timer); resolve(snapshot); });
            const send = () => preview.contentWindow?.postMessage({source: 'tlp-parent', type: 'inspect', id}, '*');
            send();
            setTimeout(() => { if (inspectWaiters.has(id)) send(); }, 400); // retry once if the frame was still loading
        });
    }

    function webTests(snap) {
        if (!snap) return [['Preview loaded', false]];
        const title = labTitle.toLowerCase();
        const text = snap.text || '';
        if (title.includes('hello')) return [['Preview loaded', snap.hasBody], ['Hello text shown', /hello/i.test(text)]];
        if (title.includes('addition')) return [['Preview loaded', snap.hasBody], ['Addition result shown', /\b(7|12|30|42)\b/.test(text)]];
        if (title.includes('question')) return [['Question control exists', snap.field], ['Feedback area exists', snap.feedback]];
        if (title.includes('counter')) return [['Counter exists', snap.count], ['Interactive button exists', snap.button]];
        return [['Preview rendered', snap.hasBody && text.length > 0]];
    }

    async function runTests() {
        const myRun = ++runId;
        const current = () => myRun === runId;
        clearTimeout(liveTimer);
        try {
            if (isPython) {
                setStatus('Running tests…', true);
                const output = await runPython();
                if (!current()) return;
                showOutput('PYTHON TEST', '✓ Program executed successfully.\n\n' + output);
                setStatus('Python test');
                return;
            }
            if (isSql) {
                setStatus('Running tests…', true);
                const output = await runSql();
                if (!current()) return;
                showOutput('SQL TEST', '✓ Query executed successfully.\n\n' + output);
                setStatus('SQL test');
                return;
            }
            showWeb(editor.value);
            await new Promise(resolve => setTimeout(resolve, 150));
            const tests = webTests(await inspectPreview());
            if (!current()) return;
            const passed = tests.filter(x => x[1]).length;
            showOutput('TEST RESULT', tests.map(x => (x[1] ? '✓ ' : '✗ ') + x[0]).join('\n') + '\n\nScore: ' + passed + '/' + tests.length);
            outputMode.textContent = 'Test result';
        } catch (error) {
            if (!current()) return;
            showOutput('TEST FAILED', error.message || String(error), true);
            setStatus('Test failed');
        } finally {
            if (current()) { runButton.classList.remove('is-busy'); runButton.textContent = '▶ Run code'; }
        }
    }

    window.addEventListener('message', event => {
        if (event.source !== preview.contentWindow || event.data?.source !== 'tlp-lab') return;
        const type = event.data.type;
        if (type === 'inspect') { inspectWaiters.get(event.data.id)?.(event.data.snapshot); inspectWaiters.delete(event.data.id); return; }
        if (type === 'ready') outputMode.textContent = 'Live preview · ready';
        if (type === 'log') outputMode.textContent = 'Live preview · console output';
        if (type === 'error') outputMode.textContent = 'Live preview · JavaScript error';
    });

    runButton.addEventListener('click', runCode);
    testButton.addEventListener('click', runTests);
    // Live preview: re-render shortly after the learner stops typing (web labs only).
    function scheduleLivePreview() {
        if (!isWeb || !liveToggle.checked) return;
        clearTimeout(liveTimer);
        outputMode.textContent = 'Live preview · updating…';
        liveTimer = setTimeout(() => { showWeb(editor.value); outputMode.textContent = 'Live preview'; }, 600);
    }
    editor.addEventListener('input', () => { updateEditorMeta(); scheduleLivePreview(); });
    editor.addEventListener('scroll', () => { lines.scrollTop = editor.scrollTop; });
    liveToggle.addEventListener('change', () => { if (liveToggle.checked) scheduleLivePreview(); else outputMode.textContent = 'Live preview · auto-update off (press Run)'; });
    if (!isWeb) liveToggleWrap.hidden = true;
    document.addEventListener('keydown', event => {
        if (event.key === 'Escape' && preview.classList.contains('preview-expanded')) expandButton.click();
    });
    editor.addEventListener('keydown', event => {
        if ((event.ctrlKey || event.metaKey) && event.key === 'Enter') { event.preventDefault(); runCode(); }
        else if (event.shiftKey && event.key === 'Enter') { event.preventDefault(); runTests(); }
        else if (event.key === 'Tab') {
            event.preventDefault();
            const start = editor.selectionStart, end = editor.selectionEnd;
            editor.value = editor.value.slice(0,start) + '  ' + editor.value.slice(end);
            editor.selectionStart = editor.selectionEnd = start + 2;
            updateEditorMeta();
            scheduleLivePreview();
        }
    });

    resetButton.addEventListener('click', () => {
        editor.value = starter;
        updateEditorMeta();
        editor.focus();
        runCode();
    });

    expandButton.addEventListener('click', () => {
        preview.classList.toggle('preview-expanded');
        expandButton.textContent = preview.classList.contains('preview-expanded') ? 'Close preview ↙' : 'Expand preview ↗';
    });

    document.querySelector('.w3l-save-form')?.addEventListener('submit', () => { savedCode.value = editor.value || ''; });

    // Surface any unexpected script error in the status line instead of failing silently.
    window.addEventListener('error', event => {
        outputMode.textContent = 'Lab script error: ' + (event.message || 'unknown error');
    });

    window.__labReady = true;
    updateEditorMeta();
    runCode();
})();
