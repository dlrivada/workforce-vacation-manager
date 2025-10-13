// ES: Processor para Artillery: obtiene semanas garantizadas y elige una al azar.
// EN: Artillery processor: fetch guaranteed weeks and pick one at random.
'use strict';

const https = require('https');
const http = require('http');

function httpGetJSON(url) {
  return new Promise((resolve, reject) => {
    const lib = url.startsWith('https') ? https : http;
    const req = lib.get(url, (res) => {
      let data = '';
      res.on('data', (chunk) => (data += chunk));
      res.on('end', () => {
        try {
          resolve(JSON.parse(data));
        } catch (e) {
          reject(e);
        }
      });
    });
    req.on('error', reject);
  });
}

module.exports = {
  async before(ctx, events, done) {
    try {
      const base = process.env.ARTILLERY_TARGET || 'http://app:3001';
      const period = process.env.PERIOD || '2026';
      const dept = process.env.DEPT || 'engineering';
      const forced = process.env.HOT_DAY;              // ES: permite forzar día EN: allow to force day
      if (forced) {
        ctx.vars.weekStart = forced;
        ctx.vars.period = period;
        ctx.vars.dept = dept;
        return done();
      }
      const json = await httpGetJSON(`${base}/admin/guaranteed-weeks?period=${period}&dept=${dept}`);
      if (!json.weeks?.length) throw new Error('No guaranteed weeks');
      ctx.vars.weekStart = json.weeks[0].startDay;     // ES: o random si prefieres EN: or random if you prefer
      ctx.vars.period = period;
      ctx.vars.dept = dept;
      done();
    } catch (e) {
      console.error('processor.before error:', e);
      // ES: último recurso: fijo conocido para que no mande startDay vacío EN: last resort: known fixed so it doesn't send empty startDay
      ctx.vars.weekStart = process.env.HOT_DAY || '2025-11-20';
      ctx.vars.period = process.env.PERIOD || '2026';
      ctx.vars.dept = process.env.DEPT || 'engineering';
      done();
    }
  }
};

