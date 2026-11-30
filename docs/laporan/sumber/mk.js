const C='#4b5563', RH=32, HH=36, W=250;
const warna={biru:'#cfe2ff',hijau:'#c8f2c8',oranye:'#fdd9a0'};
const ty=(y0,i)=>y0+HH+i*RH+RH/2;
const tbl=(x,y,nama,w,kolom)=>{let s=`<g transform="translate(${x},${y})"><rect width="${W}" height="${HH+kolom.length*RH}" fill="#fff" stroke="#b9bcc2" stroke-width="1"/><rect width="${W}" height="${HH}" fill="${warna[w]}" stroke="#b9bcc2" stroke-width="1"/><text x="12" y="23" class="h">${nama}</text>`;
kolom.forEach((k,i)=>{const yy=HH+i*RH;s+=`<rect y="${yy}" width="${W}" height="${RH}" fill="${i%2?'#efefef':'#fff'}" stroke="#b9bcc2" stroke-width="1"/><text x="12" y="${yy+21}" class="${i==0?'k':'i'}">${k}</text>`});return s+'</g>'};
// simbol di ujung garis: dir=+1 garis datang dari kanan ke tepi kiri tabel? x = tepi tabel, d = arah menjauh dari tabel (+1 kanan, -1 kiri)
const banyak=(x,y,d)=>`<path d="M${x+d*16} ${y} L${x} ${y-9} M${x+d*16} ${y} L${x} ${y} M${x+d*16} ${y} L${x} ${y+9} M${x+d*16} ${y-9} V${y+9}" stroke="${C}" stroke-width="2" fill="none"/>`;
const satuWajib=(x,y,d)=>`<path d="M${x+d*10} ${y-9} V${y+9} M${x+d*17} ${y-9} V${y+9}" stroke="${C}" stroke-width="2"/>`;
const nolSatu=(x,y,d)=>`<path d="M${x+d*10} ${y-9} V${y+9}" stroke="${C}" stroke-width="2"/><circle cx="${x+d*22}" cy="${y}" r="6" fill="#fff" stroke="${C}" stroke-width="2"/>`;
const Y=60, XP=40, XT=380, XB=720;
const yNis=ty(Y,5), yNisT=ty(Y,4), yKode=ty(Y,0), yKodeT=ty(Y,1);
const svg=`<svg xmlns="http://www.w3.org/2000/svg" width="1010" height="${Y+HH+10*RH+90}"><style>text{font-family:Inter,'Segoe UI',Arial,sans-serif}.h{font-size:14px;font-weight:700;fill:#1f2937}.k{font-size:13px;fill:#1f2937}.i{font-size:13px;font-style:italic;fill:#374151}.n{font-size:12px;fill:#4b5563}</style><rect width="100%" height="100%" fill="#fff"/>
${tbl(XP,Y,'pengguna','biru',['username','password_hash','salt','role','nama_lengkap','nis','kelas'])}
${tbl(XT,Y,'transaksi','oranye',['id_transaksi','kode_buku','judul_buku','nama_peminjam','nis_peminjam','tanggal_pinjam','tanggal_kembali','status_peminjaman','kondisi_kembali','denda'])}
${tbl(XB,Y,'buku','hijau',['kode_buku','judul','penulis','lokasi_rak','tersedia','kategori','tahun','foto_path'])}
<path d="M${XP+W} ${yNis} H${XP+W+45} V${yNisT} H${XT}" stroke="${C}" stroke-width="2" fill="none" stroke-dasharray="6 4"/>${nolSatu(XP+W,yNis,1)}${banyak(XT,yNisT,-1)}
<path d="M${XB} ${yKode} H${XB-45} V${yKodeT} H${XT+W}" stroke="${C}" stroke-width="2" fill="none"/>${satuWajib(XB,yKode,-1)}${banyak(XT+W,yKodeT,1)}
<text x="${XP}" y="${Y+HH+10*RH+40}" class="n">Garis tegas: foreign key fk_transaksi_buku (buku 1 : N transaksi, ON DELETE CASCADE).</text>
<text x="${XP}" y="${Y+HH+10*RH+60}" class="n">Garis putus-putus: relasi logis pengguna.nis ke transaksi.nis_peminjam (tanpa FK, riwayat tetap utuh walau akun dihapus).</text></svg>`;
require('fs').writeFileSync('erd.html','<meta charset="utf-8"><body style="margin:0;background:#fff">'+svg);
console.log(Y+HH+10*RH+90);
