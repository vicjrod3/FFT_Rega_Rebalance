"""B5: names and descriptions for the prestige jobs (Regabond 2026-12-31; research/new_player_jobs.md). Text side only:
job rows 142, 143 and 146-148 in every job.en.nxd copy (the parent job's other columns: card, icon, help page; the
job command points at the prestige skillset), and skillset rows 77-81 in every jobcommand.en.nxd copy (icon and the
other columns from the story command whose abilities they hold; no special menu). The jobs and skillsets themselves are
written at runtime (PrestigeJobs.cs). Idempotent.
Usage: python -I -X utf8 tools/prestige_job_text.py <FF16Tools.CLI.exe> <work dir>"""
import glob, os, shutil, sqlite3, subprocess, sys
TOOL, WORK = sys.argv[1:3]
MOD = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'FFT.Regabonds.Rebalance')

# job, parent job, skillset, story command (columns copied), job name, job text, command name, command text
JOBS = [
    (142, 76, 77, 40, 'Holy Knight',
     'A knight of the faith baptized by the Church. The job command Holy Sword strikes with a blessed blade that also '
     'inflicts status ailments. Prestige job of the knight: shares its level and JP.',
     'Holy Sword',
     "Holy knight job command. Smites foes with sword techniques that can also inflict status ailments. Unit must be "
     "equipped with a sword or knight's sword."),
    (143, 78, 78, 64, 'Divine Knight',
     'A devout knight sworn to the Father. The job command Unyielding Blade strikes while destroying the foe\'s '
     'equipment. Prestige job of the monk: shares its level and JP.',
     'Unyielding Blade',
     'Divine knight job command. Attacks opponents while simultaneously destroying their equipment. Unit must be '
     'equipped with a sword.'),
    (146, 77, 79, 37, 'Machinist',
     "An engineer reviving lost technologies. The job command Aimed Shot strikes specific parts of the target's body. "
     'Prestige job of the archer: shares its level and JP.',
     'Aimed Shot',
     "Machinist job command. Strikes specific parts of the target's body to impede their movement, or tends to allies "
     'from afar.'),
    (147, 83, 80, 142, 'Sacred Blade',
     'A mage of the Church on the surface, an assassin underneath. The job command Sacred Rites strikes from the '
     'shadows with forbidden rites. Prestige job of the thief: shares its level and JP.',
     'Sacred Rites',
     'Sacred blade job command. Rites the Church teaches its hidden blades: death, poison, doubt and a stolen heart.'),
    (148, 90, 81, 21, 'Seer',
     "A reader of the heavens and the depths. The job command Mantras calls down the sky's and the nether's wrath. "
     'Prestige job of the arithmetician: shares its level and JP.',
     'Mantras',
     'Seer job command. Calls on the sky and nether mantras: wrath, blades, maelstroms and the voids.'),
]
COPY = ['Unknown1', 'jobtype+Id', 'Unknown8', 'Unknown10', 'Unknown11', 'TexturePartsIndex', 'uijobabilityhelp+Id',
        'egg+Id', 'Unknown15', 'HideJobTree']

def run(*a): subprocess.run([TOOL, *a, '-g', 'fft'], check=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
def edit(pattern, fn):
    for p in sorted(glob.glob(os.path.join(MOD, '**', pattern), recursive=True)):
        d = os.path.join(WORK, 'in'); shutil.rmtree(d, ignore_errors=True); os.makedirs(d); shutil.copy(p, d)
        db = os.path.join(WORK, 'db.sqlite')
        if os.path.exists(db): os.remove(db)
        run('nxd-to-sqlite', '-i', d, '-o', db)
        c = sqlite3.connect(db); n = fn(c); c.commit(); c.close()
        if n:
            out = os.path.join(WORK, 'out'); shutil.rmtree(out, ignore_errors=True)
            run('sqlite-to-nxd', '-i', db, '-o', out); shutil.copy(os.path.join(out, os.path.basename(p)), p)
        print(f'{n} row(s): {os.path.relpath(p, MOD)}')

def job(c):
    t, n = '"Job-en"', 0
    cols = ', '.join(f'"{k}"' for k in COPY)
    for jid, parent, cmd, _, name, text, _, _ in JOBS:
        src = c.execute(f'select {cols} from {t} where Key=?', (parent,)).fetchone()
        want = (name, text, cmd) + tuple(src)
        row = c.execute(f'select Name, Description, "jobcommand+Id", {cols} from {t} where Key=?', (jid,)).fetchone()
        if row is not None and tuple(row) == want: continue
        sets = ', '.join(['Name=?', 'Description=?', '"jobcommand+Id"=?'] + [f'"{k}"=?' for k in COPY])
        if row is None:
            c.execute(f'insert into {t} (Key) values (?)', (jid,))
        c.execute(f'update {t} set {sets} where Key=?', want + (jid,)); n += 1
    return n

def cmd(c):
    t, n = '"JobCommand-en"', 0
    for _, _, cid, story, _, _, name, text in JOBS:
        icon, u14 = c.execute(f'select IconId, Unknown14 from {t} where Key=?', (story,)).fetchone()
        want = (name, text, icon, u14, 0)
        row = c.execute(f'select Name, Description, IconId, Unknown14, UiDialogId from {t} where Key=?', (cid,)).fetchone()
        if row is not None and tuple(row) == want: continue
        if row is None:
            c.execute(f'insert into {t} (Key, DLCFlags, Unknown1C) values (?,0,0)', (cid,))
        c.execute(f'update {t} set Name=?, Description=?, IconId=?, Unknown14=?, UiDialogId=? where Key=?', want + (cid,)); n += 1
    return n

edit('job.en.nxd', job)
edit('jobcommand.en.nxd', cmd)
