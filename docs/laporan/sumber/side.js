function side(aktif, labels, peran){
  let h='<div class="b" style="left:20px;top:20px;width:210px;height:760px"></div><div class="b x" style="left:36px;top:36px;width:42px;height:42px"></div><div class="t h2" style="left:90px;top:36px">pelita\npustaka.</div>';
  labels.forEach((l,i)=>{h+=`<div class="b ${i==aktif?'d':''} pill c" style="left:38px;top:${120+i*62}px;width:174px;height:46px">${l}</div>`});
  h+=`<div class="b g" style="left:38px;top:410px;width:174px;height:150px"><b>Buku baru,\nperspektif baru.</b><br><span class="s">Buka Senin–Jumat</span></div><div class="t" style="left:40px;top:690px">Masuk sebagai ${peran}\n<b>Nama pengguna</b>\n<span class="s">Keluar akun ↗</span></div>`;
  document.getElementById('side').innerHTML=h;
}
