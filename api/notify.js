// 새 독후감 이메일 알림 (Vercel 서버 함수)
//   POST /api/notify   헤더 x-hook-secret(공유 비밀값)   본문: { uid, book, dept }  ← 데이터베이스(독후감 저장 트리거)가 호출
//   → 비밀값 확인 후, 관리자 이메일로 "○○ 님이 독후감을 올렸어요" 메일을 보냅니다.
// 필요한 Vercel 환경 변수(없으면 아무것도 보내지 않고 조용히 끝납니다):
//   RESEND_API_KEY  Resend(resend.com) API 키
//   NOTIFY_TO       받을 관리자 이메일 (여러 명이면 쉼표로 구분)
//   NOTIFY_HOOK_SECRET  데이터베이스 트리거와 같은 비밀값
//   NOTIFY_FROM     (선택) 보내는 사람. 기본값: 서부 리딩 메이트 <onboarding@resend.dev>
// 직원 이름·이메일은 코드에 넣지 않습니다(이름은 로그인 정보에서 읽음).
const SB_URL = "https://hgmbzxevnlyxnmzvqmep.supabase.co";
const SB_PUB = "sb_publishable_U38MxlFTGyb63yknh1otEA_jKJw7oAr";
const SITE = "https://seobu-reading-mate.vercel.app";
const last = new Map(); // 같은 사람이 짧은 시간에 여러 번 보내지 못하게
const esc = (s) => String(s == null ? "" : s).replace(/[&<>"]/g, (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;" }[c]));

module.exports = async (req, res) => {
  res.setHeader("Cache-Control", "no-store");
  if (req.method !== "POST") { res.statusCode = 405; return res.end(JSON.stringify({ error: "POST only" })); }
  const send = (code, o) => { res.statusCode = code; res.setHeader("Content-Type", "application/json"); res.end(JSON.stringify(o)); };
  const key = process.env.RESEND_API_KEY, to = String(process.env.NOTIFY_TO || "").split(",").map((x) => x.trim()).filter(Boolean);
  console.log("notify: called", { hasKey: !!key, recipients: to.length });
  if (!key || !to.length) return send(200, { ok: false, reason: "not_configured", hasKey: !!key, hasTo: to.length > 0, hasHook: !!process.env.NOTIFY_HOOK_SECRET });
  let body = req.body;
  if (typeof body === "string") { try { body = JSON.parse(body); } catch (e) { body = {}; } }
  body = body || {};
  // 데이터베이스가 새 독후감을 저장할 때 직접 부르는 방식(공유 비밀값 확인) — 누가 어떤 화면에서 올려도 빠짐없이 알림
  const hs = process.env.NOTIFY_HOOK_SECRET, sent = String(req.headers["x-hook-secret"] || "");
  if (!hs || sent !== hs) return send(401, { error: "not allowed" });
  const me = { name: String(body.uid || ""), dept: String(body.dept || "") };
  console.log("notify: hook", { hasName: !!me.name });
  if (!me.name) return send(400, { error: "bad request" });
  const now = Date.now();
  if (now - (last.get(me.name) || 0) < 15000) return send(200, { ok: false, reason: "throttled" });
  last.set(me.name, now);
  const book = String((body && body.book) || "").slice(0, 80);
  const name = String(me.name).slice(0, 30), dept = String(me.dept || "").slice(0, 30);
  const when = new Date().toLocaleString("ko-KR", { timeZone: "Asia/Seoul", month: "long", day: "numeric", hour: "2-digit", minute: "2-digit" });
  const html = `<div style="font-family:'Malgun Gothic',sans-serif;line-height:1.7;color:#1f2937"><h2 style="margin:0 0 8px">📚 새 독후감이 올라왔어요</h2>
<p><b>${esc(name)}</b>${dept ? " (" + esc(dept) + ")" : ""} 님이 〈${esc(book || "제목 없음")}〉 독후감을 올렸어요.<br><span style="color:#6b7280">${esc(when)}</span></p>
<p><a href="${SITE}" style="display:inline-block;padding:10px 18px;border-radius:10px;background:#4f46e5;color:#fff;text-decoration:none;font-weight:700">서부 리딩 메이트에서 보기</a></p></div>`;
  try {
    const r = await fetch("https://api.resend.com/emails", {
      method: "POST", headers: { Authorization: "Bearer " + key, "Content-Type": "application/json" },
      body: JSON.stringify({ from: process.env.NOTIFY_FROM || "서부 리딩 메이트 <onboarding@resend.dev>", to, subject: `📚 ${name} 님이 독후감을 올렸어요`, html }),
    });
    const rt = await r.text().catch(() => "");
    console.log("notify: resend", r.status, rt.slice(0, 300));
    return send(200, { ok: r.ok });
  } catch (e) { console.log("notify: send failed", String(e && e.message)); return send(200, { ok: false }); }
};
