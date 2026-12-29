// Vectores AVX de 4 u 8 numeros. Sin AVX2: lo entero va en 128 bits (AVX). Con FMA si el programa se compila con +fma.
// En Piledriver guardar 256 bits de golpe es lentisimo: se guarda en dos mitades de 128.
use std::arch::x86_64::*;
pub trait Vx: Copy {
    const W: usize;
    unsafe fn set(x: f32) -> Self;
    unsafe fn ld(p: *const f32) -> Self;
    unsafe fn st(self, p: *mut f32);
    /// cuatro vectores guardados por columnas: a[0][0] a[1][0] a[2][0] a[3][0] a[0][1] ...
    unsafe fn cruza(a: [Self; 4], p: *mut f32);
    unsafe fn add(self, b: Self) -> Self;
    unsafe fn sub(self, b: Self) -> Self;
    unsafe fn mul(self, b: Self) -> Self;
    unsafe fn div(self, b: Self) -> Self;
    unsafe fn max(self, b: Self) -> Self;
    unsafe fn min(self, b: Self) -> Self;
    unsafe fn sqrt(self) -> Self;
    unsafe fn abs(self) -> Self;
    unsafe fn copysign(self, s: Self) -> Self;
    unsafe fn round(self) -> Self;
    unsafe fn pow2(self) -> Self; // 2^n con n entero en flotante
    /// self + a*b
    unsafe fn fma(self, a: Self, b: Self) -> Self;
}
#[inline(always)]
unsafe fn p2i(n: __m128) -> __m128 {
    _mm_castsi128_ps(_mm_add_epi32(_mm_slli_epi32::<23>(_mm_cvtps_epi32(n)), _mm_set1_epi32(127 << 23)))
}
#[inline(always)]
unsafe fn cruza4(a: __m128, b: __m128, c: __m128, d: __m128, p: *mut f32) {
    let (x, y, z, w) = (_mm_unpacklo_ps(a, b), _mm_unpacklo_ps(c, d), _mm_unpackhi_ps(a, b), _mm_unpackhi_ps(c, d));
    _mm_storeu_ps(p, _mm_movelh_ps(x, y));
    _mm_storeu_ps(p.add(4), _mm_movehl_ps(y, x));
    _mm_storeu_ps(p.add(8), _mm_movelh_ps(z, w));
    _mm_storeu_ps(p.add(12), _mm_movehl_ps(w, z));
}
#[derive(Clone, Copy)]
pub struct F4(pub __m128);
#[derive(Clone, Copy)]
pub struct F8(pub __m256);
macro_rules! comun {
    ($t:ident, $set1:ident, $ld:ident, $add:ident, $sub:ident, $mul:ident, $div:ident, $max:ident, $min:ident, $sqrt:ident, $and:ident, $andnot:ident, $or:ident) => {
        #[inline(always)] unsafe fn set(x: f32) -> Self { $t($set1(x)) }
        #[inline(always)] unsafe fn ld(p: *const f32) -> Self { $t($ld(p)) }
        #[inline(always)] unsafe fn add(self, b: Self) -> Self { $t($add(self.0, b.0)) }
        #[inline(always)] unsafe fn sub(self, b: Self) -> Self { $t($sub(self.0, b.0)) }
        #[inline(always)] unsafe fn mul(self, b: Self) -> Self { $t($mul(self.0, b.0)) }
        #[inline(always)] unsafe fn div(self, b: Self) -> Self { $t($div(self.0, b.0)) }
        #[inline(always)] unsafe fn max(self, b: Self) -> Self { $t($max(self.0, b.0)) }
        #[inline(always)] unsafe fn min(self, b: Self) -> Self { $t($min(self.0, b.0)) }
        #[inline(always)] unsafe fn sqrt(self) -> Self { $t($sqrt(self.0)) }
        #[inline(always)] unsafe fn abs(self) -> Self { $t($andnot($set1(-0.0), self.0)) }
        #[inline(always)] unsafe fn copysign(self, s: Self) -> Self { $t($or($andnot($set1(-0.0), self.0), $and($set1(-0.0), s.0))) }
    };
}
impl Vx for F4 {
    const W: usize = 4;
    #[inline(always)] unsafe fn cruza(a: [Self; 4], p: *mut f32) { cruza4(a[0].0, a[1].0, a[2].0, a[3].0, p) }
    comun!(F4, _mm_set1_ps, _mm_loadu_ps, _mm_add_ps, _mm_sub_ps, _mm_mul_ps, _mm_div_ps, _mm_max_ps, _mm_min_ps, _mm_sqrt_ps, _mm_and_ps, _mm_andnot_ps, _mm_or_ps);
    #[inline(always)] unsafe fn st(self, p: *mut f32) { _mm_storeu_ps(p, self.0) }
    #[inline(always)] unsafe fn round(self) -> Self { F4(_mm_round_ps::<8>(self.0)) }
    #[inline(always)] unsafe fn pow2(self) -> Self { F4(p2i(self.0)) }
    #[inline(always)] unsafe fn fma(self, a: Self, b: Self) -> Self {
        #[cfg(target_feature = "fma")] { F4(_mm_fmadd_ps(a.0, b.0, self.0)) }
        #[cfg(not(target_feature = "fma"))] { F4(_mm_add_ps(self.0, _mm_mul_ps(a.0, b.0))) }
    }
}
impl Vx for F8 {
    const W: usize = 8;
    #[inline(always)] unsafe fn cruza(a: [Self; 4], p: *mut f32) {
        cruza4(_mm256_castps256_ps128(a[0].0), _mm256_castps256_ps128(a[1].0), _mm256_castps256_ps128(a[2].0), _mm256_castps256_ps128(a[3].0), p);
        cruza4(_mm256_extractf128_ps::<1>(a[0].0), _mm256_extractf128_ps::<1>(a[1].0), _mm256_extractf128_ps::<1>(a[2].0), _mm256_extractf128_ps::<1>(a[3].0), p.add(16));
    }
    comun!(F8, _mm256_set1_ps, _mm256_loadu_ps, _mm256_add_ps, _mm256_sub_ps, _mm256_mul_ps, _mm256_div_ps, _mm256_max_ps, _mm256_min_ps, _mm256_sqrt_ps, _mm256_and_ps, _mm256_andnot_ps, _mm256_or_ps);
    #[inline(always)] unsafe fn st(self, p: *mut f32) {
        _mm_storeu_ps(p, _mm256_castps256_ps128(self.0));
        _mm_storeu_ps(p.add(4), _mm256_extractf128_ps::<1>(self.0));
    }
    #[inline(always)] unsafe fn round(self) -> Self { F8(_mm256_round_ps::<8>(self.0)) }
    #[inline(always)] unsafe fn pow2(self) -> Self {
        let a = p2i(_mm256_castps256_ps128(self.0));
        let b = p2i(_mm256_extractf128_ps::<1>(self.0));
        F8(_mm256_insertf128_ps::<1>(_mm256_castps128_ps256(a), b))
    }
    #[inline(always)] unsafe fn fma(self, a: Self, b: Self) -> Self {
        #[cfg(target_feature = "fma")] { F8(_mm256_fmadd_ps(a.0, b.0, self.0)) }
        #[cfg(not(target_feature = "fma"))] { F8(_mm256_add_ps(self.0, _mm256_mul_ps(a.0, b.0))) }
    }
}
#[inline(always)]
pub unsafe fn exp<V: Vx>(x: V) -> V {
    let x = x.max(V::set(-87.0)).min(V::set(87.0));
    let n = x.mul(V::set(std::f32::consts::LOG2_E)).round();
    let r = x.fma(n, V::set(-0.693359375)).fma(n, V::set(2.12194440e-4));
    let mut p = V::set(1.0 / 720.0);
    for c in [1.0 / 120.0, 1.0 / 24.0, 1.0 / 6.0, 0.5, 1.0, 1.0] { p = V::set(c).fma(p, r); }
    p.mul(n.pow2())
}
#[inline(always)]
pub unsafe fn sig<V: Vx>(x: V) -> V { V::set(1.0).div(V::set(1.0).add(exp(V::set(0.0).sub(x)))) }
#[inline(always)]
pub unsafe fn tanh<V: Vx>(x: V) -> V { V::set(1.0).sub(V::set(2.0).div(exp(x.add(x)).add(V::set(1.0)))) }
/// x * (1 + erf(x / raiz de 2)) / 2, con erf(z) = 1 - (1 + a1 z + ... + a6 z^6)^-16 (Abramowitz y Stegun 7.1.28; error 9e-7)
#[inline(always)]
pub unsafe fn gelu<V: Vx>(x: V) -> V {
    let z = x.mul(V::set(std::f32::consts::FRAC_1_SQRT_2));
    let a = z.abs();
    let mut p = V::set(0.0000430638);
    for c in [0.0002765672, 0.0001520143, 0.0092705272, 0.0422820123, 0.0705230784, 1.0] { p = V::set(c).fma(p, a); }
    for _ in 0..4 { p = p.mul(p); }
    let e = V::set(1.0).sub(V::set(1.0).div(p)).copysign(z);
    let m = x.mul(V::set(0.5));
    m.fma(m, e)
}
