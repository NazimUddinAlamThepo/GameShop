// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

// Wishlist functionality with filled/unfilled states
document.addEventListener('click', function (e) {
	var btn = e.target.closest && e.target.closest('.js-wishlist-btn');
	if (!btn) return;

	e.preventDefault();
	var productId = btn.getAttribute('data-product-id');
	if (!productId) return;

	// Check if currently filled (in wishlist)
	var isFilled = btn.classList.contains('filled');
	var url = isFilled ? '/Wishlist/Remove' : '/Wishlist/Add';

	fetch(url, {
		method: 'POST',
		headers: {
			'Content-Type': 'application/x-www-form-urlencoded',
			'RequestVerificationToken': getAntiForgeryToken()
		},
		body: 'id=' + encodeURIComponent(productId)
	}).then(function (r) {
		if (r.ok) {
			var icon = btn.querySelector('i');
			
			if (isFilled) {
				// Check if this is on the wishlist page (has js-wishlist-remove class)
				if (btn.classList.contains('js-wishlist-remove')) {
					// On wishlist page - remove the entire card with animation
					var card = btn.closest('.col-md-4');
					if (card) {
						card.style.transition = 'all 0.3s ease';
						card.style.opacity = '0';
						card.style.transform = 'scale(0.8)';
						setTimeout(function() {
							card.remove();
							// Check if wishlist is now empty
							var remainingCards = document.querySelectorAll('.col-md-4:has(.js-wishlist-remove)');
							if (remainingCards.length === 0) {
								// Reload page to show empty message
								location.reload();
							}
						}, 300);
					}
				} else {
					// On product pages - change to unfilled
					btn.classList.remove('filled');
					icon.classList.remove('fas');
					icon.classList.add('far');
				}
			} else {
				// Add to wishlist - change to filled
				btn.classList.add('filled');
				icon.classList.remove('far');
				icon.classList.add('fas');
			}
			refreshWishlistCount();
		}
	}).catch(function () { });
});

function getAntiForgeryToken() {
	var el = document.querySelector('input[name="__RequestVerificationToken"]');
	return el ? el.value : '';
}

// Move to cart handler
document.addEventListener('click', function (e) {
	var btn = e.target.closest && e.target.closest('.js-move-to-cart');
	if (!btn) return;

	e.preventDefault();
	var productId = btn.getAttribute('data-product-id');
	if (!productId) return;

	fetch('/Wishlist/MoveToCart', {
		method: 'POST',
		headers: {
			'Content-Type': 'application/x-www-form-urlencoded',
			'RequestVerificationToken': getAntiForgeryToken()
		},
		body: 'id=' + encodeURIComponent(productId)
	}).then(function (r) {
		if (r.ok) {
			// Remove the wishlist product card with animation
			var card = btn.closest('.col-md-4');
			if (card) {
				card.style.transition = 'all 0.3s ease';
				card.style.opacity = '0';
				card.style.transform = 'scale(0.8)';
				setTimeout(function() {
					card.remove();
					// Check if wishlist is now empty
					var remainingCards = document.querySelectorAll('.col-md-4:has(.js-move-to-cart)');
					if (remainingCards.length === 0) {
						// Reload page to show empty message
						location.reload();
					}
				}, 300);
			}
			refreshWishlistCount();
			refreshCartBadge();
		}
	}).catch(function () { });
});

// Refresh wishlist count and update navbar badge
function refreshWishlistCount() {
	fetch('/Wishlist/Count')
		.then(r => r.json())
		.then(count => {
			// Update navbar badge
			var badge = document.getElementById('wishlistCount');
			if (badge) {
				if (count > 0) {
					badge.textContent = count;
					badge.style.display = 'inline';
				} else {
					badge.style.display = 'none';
				}
			}
			
			// Update sidebar badge
			var sidebarBadge = document.getElementById('wishlistCountSidebar');
			if (sidebarBadge) {
				if (count > 0) {
					sidebarBadge.textContent = count;
					sidebarBadge.style.display = 'inline';
				} else {
					sidebarBadge.style.display = 'none';
				}
			}
		}).catch(() => {});
}

// Initialize wishlist button states on page load
function initWishlistStates() {
	fetch('/Wishlist/GetWishlistProductIds')
		.then(r => r.json())
		.then(productIds => {
			if (!productIds || !productIds.length) return;
			
			// Find all wishlist buttons and update their state
			var buttons = document.querySelectorAll('.js-wishlist-btn');
			buttons.forEach(function(btn) {
				var productId = parseInt(btn.getAttribute('data-product-id'));
				if (productIds.includes(productId)) {
					// Product is in wishlist - show filled heart
					btn.classList.add('filled');
					var icon = btn.querySelector('i');
					if (icon) {
						icon.classList.remove('far');
						icon.classList.add('fas');
					}
				}
			});
		}).catch(() => {});
}

// Call refresh and init on DOM load
document.addEventListener('DOMContentLoaded', function() {
	refreshWishlistCount();
	initWishlistStates();
	initSidebar();
});

// Sidebar toggle functionality
function initSidebar() {
	var sidebarWrapper = document.querySelector('.sidebar-wrapper');
	var toggleBtn = document.querySelector('.sidebar-toggle');
	
	if (!sidebarWrapper || !toggleBtn) return;
	
	// Load saved state from localStorage
	var sidebarMinimized = localStorage.getItem('sidebarMinimized') === 'true';
	if (sidebarMinimized) {
		sidebarWrapper.classList.add('minimized');
	}
	
	// Make toggle button keyboard accessible
	toggleBtn.setAttribute('role', 'button');
	toggleBtn.setAttribute('tabindex', '0');
	toggleBtn.setAttribute('aria-label', sidebarMinimized ? 'Expand sidebar' : 'Minimize sidebar');
	
	// Simple toggle between maximized and minimized
	function toggleSidebar() {
		sidebarWrapper.classList.toggle('minimized');
		var isMinimized = sidebarWrapper.classList.contains('minimized');
		
		// Save state to localStorage
		localStorage.setItem('sidebarMinimized', isMinimized);
		
		// Update ARIA label
		toggleBtn.setAttribute('aria-label', isMinimized ? 'Expand sidebar' : 'Minimize sidebar');
	}
	
	// Toggle button click handler
	toggleBtn.addEventListener('click', toggleSidebar);
	
	// Keyboard support: Enter or Space toggles
	toggleBtn.addEventListener('keydown', function(e) {
		if (e.key === 'Enter' || e.key === ' ') {
			e.preventDefault();
			toggleSidebar();
		}
	});
}
