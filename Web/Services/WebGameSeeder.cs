using Domain.Entities.Games;
using Microsoft.EntityFrameworkCore;
using Web.DAL;

namespace Web.Services;

public static class WebGameSeeder
{
    private static readonly Guid TetrisId = new("a1b2c3d4-0001-0001-0001-000000000001");

    public static async Task SeedTetrisAsync(WebDbContext db)
    {
        if (await db.Games.AnyAsync(g => g.Id == TetrisId)) return;

        var game = new Game(
            Guid.Empty, "QG System",
            "QG Tetris",
            "Классический Тетрис! Управление: ← → — двигать, ↑ / W — повернуть, ↓ — ускорить, пробел — сбросить. Собирайте линии и бейте рекорды!",
            TetrisHtml,
            "Arcade",
            null);

        // Force the ID we want (reflection since it's private set)
        typeof(Game).GetProperty("Id")!.SetValue(game, TetrisId);

        db.Games.Add(game);
        await db.SaveChangesAsync();
    }

    private const string TetrisHtml = """
<!DOCTYPE html>
<html lang="ru">
<head>
<meta charset="UTF-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>QG Tetris</title>
<style>
*{box-sizing:border-box;margin:0;padding:0}
body{background:#0a0f1a;display:flex;align-items:center;justify-content:center;height:100vh;font-family:'Courier New',monospace;overflow:hidden;}
#wrap{display:flex;gap:20px;align-items:flex-start;}
canvas{border:2px solid #00f5a0;box-shadow:0 0 20px #00f5a044;background:#050a14;}
#side{width:120px;color:#94a3b8;font-size:12px;}
#side h2{color:#00f5a0;font-size:14px;margin-bottom:8px;text-shadow:0 0 8px #00f5a0;}
.score-val{font-size:22px;color:#f0f6ff;font-weight:bold;margin:4px 0 12px;}
#next-canvas{border:1px solid #1e3a2a;margin:8px 0;}
#msg{position:fixed;inset:0;display:flex;flex-direction:column;align-items:center;justify-content:center;background:rgba(5,10,20,.88);z-index:9;}
#msg h1{color:#00f5a0;font-size:28px;text-shadow:0 0 16px #00f5a0;margin-bottom:12px;}
#msg p{color:#94a3b8;margin-bottom:20px;font-size:13px;}
button{background:linear-gradient(135deg,#00f5a0,#00d9e8);color:#000;border:none;padding:10px 28px;border-radius:8px;font-size:14px;font-weight:700;cursor:pointer;font-family:inherit;}
button:hover{filter:brightness(1.15);}
.hidden{display:none!important;}
</style>
</head>
<body>
<div id="msg">
  <h1>⬛ QG TETRIS</h1>
  <p>← → двигать &nbsp; ↑ повернуть &nbsp; ↓ ускорить &nbsp; SPACE сбросить</p>
  <button id="startBtn">▶ Начать игру</button>
</div>
<div id="wrap">
  <canvas id="c" width="200" height="400"></canvas>
  <div id="side">
    <h2>ОЧКИ</h2><div class="score-val" id="scoreEl">0</div>
    <h2>РЕКОРД</h2><div class="score-val" id="hiEl">0</div>
    <h2>УРОВЕНЬ</h2><div class="score-val" id="lvlEl">1</div>
    <h2>СЛЕД.</h2>
    <canvas id="next-canvas" width="80" height="80"></canvas>
    <p style="margin-top:16px;font-size:11px;color:#4b5563;">← → двигать<br>↑ W повернуть<br>↓ ускорить<br>SPACE сбросить</p>
  </div>
</div>
<script>
const C=document.getElementById('c'),ctx=C.getContext('2d');
const NC=document.getElementById('next-canvas'),nctx=NC.getContext('2d');
const BS=20,W=10,H=20;
const COLORS=['','#ff4d6d','#ff9f43','#ffd32a','#00f5a0','#00d9e8','#a29bfe','#fd79a8'];
const PIECES=[
  [[1,1,1,1]],
  [[1,1],[1,1]],
  [[0,1,0],[1,1,1]],
  [[1,0],[1,0],[1,1]],
  [[0,1],[0,1],[1,1]],
  [[0,1,1],[1,1,0]],
  [[1,1,0],[0,1,1]]
];
let board,piece,px,py,nextPiece,score,hiScore=0,level,lines,gameOver,rAF,dropTimer,dropInterval;

function newBoard(){return Array.from({length:H},()=>new Array(W).fill(0));}
function randPiece(){const i=Math.floor(Math.random()*PIECES.length);return{shape:PIECES[i].map(r=>[...r]),color:i+1};}

function init(){
  board=newBoard();score=0;level=1;lines=0;gameOver=false;
  dropInterval=700;dropTimer=0;
  piece=randPiece();nextPiece=randPiece();
  px=Math.floor(W/2)-Math.floor(piece.shape[0].length/2);py=0;
  update();
}

function valid(sh,ox,oy){
  for(let r=0;r<sh.length;r++)for(let c=0;c<sh[r].length;c++){
    if(!sh[r][c])continue;
    const x=ox+c,y=oy+r;
    if(x<0||x>=W||y>=H)return false;
    if(y>=0&&board[y][x])return false;
  }return true;
}
function rotate(sh){
  const R=sh[0].length,rows=sh.length;
  return Array.from({length:R},(_,c)=>Array.from({length:rows},(_,r)=>sh[rows-1-r][c]));
}
function lock(){
  piece.shape.forEach((r,ri)=>r.forEach((v,ci)=>{if(v)board[py+ri][px+ci]=piece.color;}));
  clearLines();piece=nextPiece;nextPiece=randPiece();
  px=Math.floor(W/2)-Math.floor(piece.shape[0].length/2);py=0;
  if(!valid(piece.shape,px,py)){gameOver=true;}
}
function clearLines(){
  let cleared=0;
  for(let r=H-1;r>=0;r--){
    if(board[r].every(v=>v)){board.splice(r,1);board.unshift(new Array(W).fill(0));cleared++;r++;}
  }
  if(cleared){
    const pts=[0,100,300,500,800];
    score+=pts[cleared]*level;lines+=cleared;
    level=Math.floor(lines/10)+1;
    dropInterval=Math.max(100,700-level*60);
    document.getElementById('scoreEl').textContent=score;
    document.getElementById('lvlEl').textContent=level;
    if(score>hiScore){hiScore=score;document.getElementById('hiEl').textContent=hiScore;}
  }
}
function drop(){if(valid(piece.shape,px,py+1))py++;else lock();}
function hardDrop(){while(valid(piece.shape,px,py+1))py++;lock();}

function drawBlock(ctx,x,y,color,size=BS){
  ctx.fillStyle=color;ctx.fillRect(x*size+1,y*size+1,size-2,size-2);
  ctx.fillStyle='rgba(255,255,255,0.15)';ctx.fillRect(x*size+1,y*size+1,size-2,4);
}
function render(){
  ctx.fillStyle='#050a14';ctx.fillRect(0,0,C.width,C.height);
  // grid
  ctx.strokeStyle='rgba(255,255,255,0.03)';
  for(let x=0;x<W;x++){ctx.beginPath();ctx.moveTo(x*BS,0);ctx.lineTo(x*BS,H*BS);ctx.stroke();}
  for(let y=0;y<H;y++){ctx.beginPath();ctx.moveTo(0,y*BS);ctx.lineTo(W*BS,y*BS);ctx.stroke();}
  // board
  board.forEach((row,r)=>row.forEach((v,c)=>{if(v)drawBlock(ctx,c,r,COLORS[v]);}));
  // ghost
  let gy=py;while(valid(piece.shape,px,gy+1))gy++;
  piece.shape.forEach((r,ri)=>r.forEach((v,ci)=>{
    if(v&&gy+ri!==py+ri){ctx.fillStyle='rgba(255,255,255,0.08)';ctx.fillRect((px+ci)*BS+1,(gy+ri)*BS+1,BS-2,BS-2);}
  }));
  // piece
  piece.shape.forEach((r,ri)=>r.forEach((v,ci)=>{if(v)drawBlock(ctx,px+ci,py+ri,COLORS[piece.color]);}));
  // next
  const ns=12;nctx.fillStyle='#050a14';nctx.fillRect(0,0,NC.width,NC.height);
  const ox=Math.floor((NC.width/ns-nextPiece.shape[0].length)/2);
  const oy=Math.floor((NC.height/ns-nextPiece.shape.length)/2);
  nextPiece.shape.forEach((r,ri)=>r.forEach((v,ci)=>{if(v)drawBlock(nctx,ox+ci,oy+ri,COLORS[nextPiece.color],ns);}));
}

let last=0;
function loop(ts){
  if(gameOver){showOver();return;}
  const dt=ts-last;last=ts;dropTimer+=dt;
  if(dropTimer>=dropInterval){dropTimer=0;drop();}
  render();rAF=requestAnimationFrame(loop);
}
function update(){cancelAnimationFrame(rAF);last=performance.now();dropTimer=0;rAF=requestAnimationFrame(loop);}
function showOver(){
  render();
  ctx.fillStyle='rgba(5,10,20,.7)';ctx.fillRect(0,0,C.width,C.height);
  ctx.fillStyle='#ff4d6d';ctx.font='bold 20px Courier New';ctx.textAlign='center';
  ctx.fillText('GAME OVER',C.width/2,C.height/2-16);
  ctx.fillStyle='#94a3b8';ctx.font='13px Courier New';
  ctx.fillText('Очки: '+score,C.width/2,C.height/2+12);
  ctx.fillText('Нажми ENTER',C.width/2,C.height/2+34);
  // Send score to parent page (leaderboard integration)
  if(score>0&&window.parent!==window){
    window.parent.postMessage({type:'gameScore',score:score},'*');
  }
}

document.addEventListener('keydown',e=>{
  if(gameOver){if(e.code==='Enter')init();return;}
  if(e.code==='ArrowLeft'){if(valid(piece.shape,px-1,py))px--;e.preventDefault();}
  else if(e.code==='ArrowRight'){if(valid(piece.shape,px+1,py))px++;e.preventDefault();}
  else if(e.code==='ArrowDown'){drop();dropTimer=0;e.preventDefault();}
  else if(e.code==='ArrowUp'||e.code==='KeyW'){const r=rotate(piece.shape);if(valid(r,px,py))piece.shape=r;e.preventDefault();}
  else if(e.code==='Space'){hardDrop();e.preventDefault();}
});

document.getElementById('startBtn').addEventListener('click',()=>{
  document.getElementById('msg').classList.add('hidden');init();
});
</script>
</body>
</html>
""";
}
